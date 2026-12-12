// Raizheim — servidor do Correio, do Leilão e do Âmbar (Unity Cloud Code, script "Mercado").
// Tudo que vale dinheiro mora aqui, no servidor: o saldo de Âmbar de cada jogador (dados protegidos: o celular lê,
// mas só este script escreve), as cartas do correio e os lotes do leilão. O celular só pede; quem decide é o servidor.
// Parâmetros do script (Cloud Code → Scripts → Mercado → Parameters): acao (String, obrigatório), dados (JSON).
//
// 10/12/2026. Regras do Fabricio:
//  · Correio: carta fica guardada até ser lida. Pode levar item (só não vinculado) e/ou Âmbar. Pode COBRAR: quem recebe
//    tem um prazo para aceitar (paga e leva) ou recusar; recusou ou o prazo acabou → o item volta para quem enviou.
//  · Leilão (estilo DDTank): preço inicial de lance + preço final (compra direta, opcional) + prazo. Lance mínimo = 5% acima
//    do atual. Lance nos últimos 5 minutos estende o prazo em 5 minutos. Sem taxa para anunciar. Quem é coberto recebe
//    o Âmbar de volta pelo correio; o vencedor recebe o item pelo correio; o vendedor recebe o Âmbar pelo correio.

const { DataApi } = require("@unity-services/cloud-save-1.4");

const PERMITIR_AMBAR_DE_TESTE = true;   // DESLIGAR (false) antes de lançar o jogo
const MINUTO = 60 * 1000, HORA = 60 * MINUTO;
const PRAZOS_CARTA = [1, 5, 24, 72];      // horas que quem cobra pode escolher
const PRAZOS_LEILAO = [6, 12, 24, 48];
const MAX_CARTAS = 60, MAX_LOTES_POR_JOGADOR = 10;

module.exports = async ({ params, context, logger }) => {
  const api = new DataApi(context);
  const P = context.projectId, eu = context.playerId;
  const d = params.dados || {};
  const agora = Date.now();

  // ---------- small helpers ----------
  const ler = async (custom, chave) => {
    const r = await api.getCustomItems(P, custom, [chave]);
    const x = r.data.results.find(i => i.key === chave);
    return x ? x.value : null;
  };
  const todos = async (custom) => {
    let out = [], depois;
    for (let pag = 0; pag < 10; pag++) {
      const r = await api.getCustomItems(P, custom, undefined, depois);
      out = out.concat(r.data.results);
      if (!r.data.links || !r.data.links.next || r.data.results.length === 0) break;
      depois = r.data.results[r.data.results.length - 1].key;
    }
    return out;
  };
  const gravar = (custom, chave, valor) => api.setCustomItem(P, custom, { key: chave, value: valor });
  const apagar = (custom, chave) => api.deleteCustomItem(chave, P, custom);
  const saldo = async (quem) => {
    const r = await api.getProtectedItems(P, quem, ["ambar"]);
    const x = r.data.results.find(i => i.key === "ambar");
    return x ? Number(x.value) || 0 : 0;
  };
  const mudarSaldo = async (quem, delta) => {
    const atual = await saldo(quem);
    const novo = atual + delta;
    if (novo < 0) throw new Error("sem_ambar");
    await api.setProtectedItem(P, quem, { key: "ambar", value: novo });
    return novo;
  };
  const caixa = (quem) => "correio-" + quem;
  const id = () => agora.toString(36) + Math.random().toString(36).slice(2, 8);
  const meuNome = async () => {
    const r = await api.getProtectedItems(P, eu, ["nome"]);
    const x = r.data.results.find(i => i.key === "nome");
    return x ? x.value : "Jogador";
  };
  const normal = (n) => String(n || "").trim().toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "");
  const carta = async (para, c) => {
    c.id = c.id || id(); c.enviada = c.enviada || agora;
    await gravar(caixa(para), c.id, c);
    return c;
  };
  // JsonUtility sends an empty item as {} — no instanceId = no item.
  if (d.item && !d.item.instanceId) d.item = null;
  const itemOk = (item) => item && typeof item === "object" && item.instanceId && item.definitionId && !item.vinculada;

  // Letters that waited too long for an answer go back to whoever sent them (with the item).
  const vencerCartas = async (quem) => {
    for (const x of await todos(caixa(quem))) {
      const c = x.value;
      if (c.tipo === "cobranca" && c.estado === "aguardando" && c.expira && c.expira < agora) {
        await carta(c.de, { tipo: "devolucao", deNome: "Correio", de: "", titulo: "Cobrança não respondida",
          texto: (c.paraNome || "O jogador") + " não respondeu a tempo. O item voltou para você.", item: c.item, ambar: 0 });
        await apagar(caixa(quem), c.id);
      }
    }
  };

  // Auctions whose time ran out: the item to the winner, the Âmbar to the seller; no bid → the item back to the seller.
  const fecharLote = async (l, motivo) => {
    if (l.quemLance) {
      await carta(l.quemLance, { tipo: "leilao", de: "", deNome: "Leilão", titulo: "Você arrematou " + l.nomeItem,
        texto: motivo === "compra" ? "Compra direta concluída." : "O seu lance foi o maior.", item: l.item, ambar: 0 });
      await mudarSaldo(l.vendedor, l.lance);
      await carta(l.vendedor, { tipo: "leilao", de: "", deNome: "Leilão", titulo: "Vendido: " + l.nomeItem,
        texto: (l.quemLanceNome || "Alguém") + " levou por " + l.lance + " Âmbar (já está no seu saldo).", item: null, ambar: 0 });
    } else {
      await carta(l.vendedor, { tipo: "leilao", de: "", deNome: "Leilão", titulo: "Não vendido: " + l.nomeItem,
        texto: "Ninguém deu lance. O item voltou para você.", item: l.item, ambar: 0 });
    }
    await apagar("leilao", l.id);
  };
  const vencerLeilao = async () => {
    for (const x of await todos("leilao")) if (x.value.expira < agora) await fecharLote(x.value, "tempo");
  };

  const resposta = async (extra) => Object.assign({ ok: true, erro: "", ambar: await saldo(eu), agora: agora }, extra || {});
  const falha = (erro) => ({ ok: false, erro: erro });

  try {
    switch (params.acao) {
      // ---------- account ----------
      case "entrar": {
        const nome = String(d.nome || "").trim().slice(0, 20);
        if (nome.length >= 2) {
          const chave = normal(nome);
          const dono = await ler("nomes", chave);
          if (!dono || dono === eu) { await gravar("nomes", chave, eu); await api.setProtectedItem(P, eu, { key: "nome", value: nome }); }
        }
        await vencerCartas(eu);
        const cartas = (await todos(caixa(eu))).map(x => x.value);
        return await resposta({ novas: cartas.filter(c => !c.lida).length });
      }
      case "saldo": return await resposta();
      case "ambarTeste": {
        if (!PERMITIR_AMBAR_DE_TESTE) return falha("Desligado.");
        await mudarSaldo(eu, Math.max(0, Math.min(100000, Number(d.quantidade) || 0)));
        return await resposta();
      }

      // ---------- mail ----------
      case "cartas": {
        await vencerCartas(eu);
        const cartas = (await todos(caixa(eu))).map(x => x.value).sort((a, b) => b.enviada - a.enviada);
        return await resposta({ cartas: cartas });
      }
      case "ler": {
        const c = await ler(caixa(eu), d.id); if (!c) return falha("Carta não encontrada.");
        c.lida = true; await gravar(caixa(eu), c.id, c); return await resposta();
      }
      case "enviar": {
        const destino = await ler("nomes", normal(d.para));
        if (!destino) return falha("Não existe jogador com esse nome.");
        if (destino === eu) return falha("Você não pode enviar para você mesmo.");
        const minhas = await todos(caixa(destino));
        if (minhas.length >= MAX_CARTAS) return falha("O correio de " + d.para + " está cheio.");
        const item = d.item || null, ambar = Math.max(0, Math.floor(Number(d.ambar) || 0)), preco = Math.max(0, Math.floor(Number(d.preco) || 0));
        if (item && !itemOk(item)) return falha("Esse item não pode ser enviado (vinculado).");
        if (preco > 0 && !item) return falha("Para cobrar, anexe um item.");
        if (ambar > 0) await mudarSaldo(eu, -ambar);
        const horas = PRAZOS_CARTA.includes(Number(d.horas)) ? Number(d.horas) : 24;
        const nome = await meuNome();
        await carta(destino, {
          tipo: preco > 0 ? "cobranca" : "carta", estado: preco > 0 ? "aguardando" : "", de: eu, deNome: nome, paraNome: d.para,
          titulo: String(d.titulo || (preco > 0 ? "Venda direta" : "Carta")).slice(0, 40), texto: String(d.texto || "").slice(0, 400),
          item: item, ambar: ambar, preco: preco, expira: preco > 0 ? agora + horas * HORA : 0, lida: false
        });
        return await resposta();
      }
      case "pegar": {   // take what a normal letter carries (item and/or Âmbar)
        const c = await ler(caixa(eu), d.id); if (!c) return falha("Carta não encontrada.");
        if (c.tipo === "cobranca") return falha("Essa carta é uma cobrança: aceite ou recuse.");
        const item = c.item;
        if (c.ambar > 0) await mudarSaldo(eu, c.ambar);
        c.item = null; c.ambar = 0; c.lida = true; await gravar(caixa(eu), c.id, c);
        return await resposta({ item: item });
      }
      case "aceitar": { // pay a direct sale and take the item
        const c = await ler(caixa(eu), d.id); if (!c || c.tipo !== "cobranca" || c.estado !== "aguardando") return falha("Cobrança não encontrada.");
        if (c.expira < agora) { await vencerCartas(eu); return falha("O prazo dessa cobrança acabou."); }
        await mudarSaldo(eu, -c.preco);
        await mudarSaldo(c.de, c.preco);
        await carta(c.de, { tipo: "carta", de: "", deNome: "Correio", titulo: "Venda aceita",
          texto: (c.paraNome || "O jogador") + " pagou " + c.preco + " Âmbar (já está no seu saldo).", item: null, ambar: 0 });
        const item = c.item;
        await apagar(caixa(eu), c.id);
        return await resposta({ item: item });
      }
      case "recusar": {
        const c = await ler(caixa(eu), d.id); if (!c || c.tipo !== "cobranca") return falha("Cobrança não encontrada.");
        await carta(c.de, { tipo: "devolucao", de: "", deNome: "Correio", titulo: "Cobrança recusada",
          texto: (c.paraNome || "O jogador") + " recusou. O item voltou para você.", item: c.item, ambar: 0 });
        await apagar(caixa(eu), c.id);
        return await resposta();
      }
      case "apagar": {
        const c = await ler(caixa(eu), d.id); if (!c) return await resposta();
        if (c.item || c.ambar > 0 || c.tipo === "cobranca") return falha("Pegue o que está na carta antes de apagar.");
        await apagar(caixa(eu), c.id);
        return await resposta();
      }

      // ---------- auction ----------
      case "leilao": {
        await vencerLeilao();
        const busca = normal(d.busca), cat = String(d.categoria || "");
        const lotes = (await todos("leilao")).map(x => x.value)
          .filter(l => (!cat || l.categoria === cat) && (!busca || normal(l.nomeItem).includes(busca)))
          .sort((a, b) => a.expira - b.expira).slice(0, 80);
        return await resposta({ lotes: lotes, eu: eu });
      }
      case "anunciar": {
        const item = d.item;
        if (!itemOk(item)) return falha("Esse item não pode ir ao leilão (vinculado).");
        const meus = (await todos("leilao")).filter(x => x.value.vendedor === eu);
        if (meus.length >= MAX_LOTES_POR_JOGADOR) return falha("Você já tem " + MAX_LOTES_POR_JOGADOR + " itens no leilão.");
        const inicial = Math.max(1, Math.floor(Number(d.inicial) || 0)), final = Math.max(0, Math.floor(Number(d.final) || 0));
        if (final > 0 && final < inicial) return falha("O preço final tem que ser maior que o inicial.");
        const horas = PRAZOS_LEILAO.includes(Number(d.horas)) ? Number(d.horas) : 24;
        const l = { id: id(), vendedor: eu, vendedorNome: await meuNome(), item: item, nomeItem: String(d.nomeItem || "Item").slice(0, 40),
          raridade: Number(d.raridade) || 0, forja: Number(item.forgeLevel) || 0, categoria: String(d.categoria || "outros"),
          inicial: inicial, final: final, lance: 0, quemLance: "", quemLanceNome: "", expira: agora + horas * HORA, criado: agora };
        await gravar("leilao", l.id, l);
        return await resposta({ lote: l });
      }
      case "lance": {
        const l = await ler("leilao", d.id); if (!l || l.expira < agora) return falha("Esse leilão já acabou.");
        if (l.vendedor === eu) return falha("Você não pode dar lance no seu próprio item.");
        if (l.quemLance === eu) return falha("O maior lance já é seu.");
        const minimo = l.lance > 0 ? Math.ceil(l.lance * 1.05) : l.inicial;
        let valor = Math.floor(Number(d.valor) || 0);
        if (valor < minimo) return falha("O lance mínimo é " + minimo + " Âmbar.");
        if (l.final > 0 && valor >= l.final) valor = l.final;
        await mudarSaldo(eu, -valor);
        if (l.quemLance) await carta(l.quemLance, { tipo: "carta", de: "", deNome: "Leilão", titulo: "Seu lance foi coberto",
          texto: "Alguém deu um lance maior em " + l.nomeItem + ". Seu Âmbar voltou.", item: null, ambar: l.lance });
        l.lance = valor; l.quemLance = eu; l.quemLanceNome = await meuNome();
        if (l.final > 0 && valor >= l.final) { await fecharLote(l, "compra"); return await resposta({ arrematou: true }); }
        if (l.expira - agora < 5 * MINUTO) l.expira = agora + 5 * MINUTO;
        await gravar("leilao", l.id, l);
        return await resposta({ lote: l });
      }
      case "comprar": {
        const l = await ler("leilao", d.id); if (!l || l.expira < agora) return falha("Esse leilão já acabou.");
        if (!l.final) return falha("Esse item não tem compra direta.");
        if (l.vendedor === eu) return falha("Esse item é seu.");
        await mudarSaldo(eu, -l.final);
        if (l.quemLance) await carta(l.quemLance, { tipo: "carta", de: "", deNome: "Leilão", titulo: "Item comprado por outro",
          texto: l.nomeItem + " foi comprado direto. Seu Âmbar voltou.", item: null, ambar: l.lance });
        l.lance = l.final; l.quemLance = eu; l.quemLanceNome = await meuNome();
        await fecharLote(l, "compra");
        return await resposta({ arrematou: true });
      }
      case "cancelar": { // only without bids
        const l = await ler("leilao", d.id); if (!l || l.vendedor !== eu) return falha("Lote não encontrado.");
        if (l.quemLance) return falha("Já tem lance: não dá para cancelar.");
        await carta(eu, { tipo: "leilao", de: "", deNome: "Leilão", titulo: "Anúncio cancelado", texto: "O item voltou para você.", item: l.item, ambar: 0 });
        await apagar("leilao", l.id);
        return await resposta();
      }
    }
    return falha("Ação desconhecida.");
  } catch (e) {
    if (e && e.message === "sem_ambar") return falha("Âmbar insuficiente.");
    logger.error("Mercado " + params.acao + ": " + (e && e.message));
    return falha("Erro no servidor. Tente de novo.");
  }
};

module.exports.params = { acao: { type: "String", required: true }, dados: { type: "JSON", required: false } };
