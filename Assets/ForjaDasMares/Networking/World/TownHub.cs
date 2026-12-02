using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace ForjaDasMares.Networking
{
    [DefaultExecutionOrder(230)]
    public sealed class TownHub:MonoBehaviour
    {
        [SerializeField]RegionalWorld world;
        [SerializeField]Vector3[] arrivalPoints;
        // New city: the expedition board stays where the scene puts it (in front of the instance hall).
        [SerializeField]bool fixedExpeditionPlace;
        public string Notice {get;private set;}
        public string CurrentNotice => Historia.Objetivo ?? Notice;
        public Vector3[] ArrivalPoints=>arrivalPoints;
        WorldClickTarget[] targets;
        bool travelling;
        public bool IsTravelling=>travelling;
        public void Configure(RegionalWorld region,Vector3[] spawn){world=region;arrivalPoints=spawn;}
        public void Speak(string message)=>Notice=message;
        void Start()
        {
            targets = FindObjectsByType<WorldClickTarget>(FindObjectsSortMode.None);
            foreach (var target in targets)
            {
                if (!target.Label.StartsWith("Expedições")) continue;
                // 02/12/2026: the hall of the explorations. The whole purple cathedral is clickable and lights up.
                target.Configure("Salão das Explorações", 3.5f);
                var hall = GameObject.Find("SalaoInstancias");
                if (hall != null)
                {
                    var parts = hall.GetComponentsInChildren<Renderer>();
                    if (parts.Length > 0)
                    {
                        var size = parts[0].bounds; foreach (var r in parts) size.Encapsulate(r.bounds);
                        target.Realce = parts;
                        target.ClicavelEmVolta(Mathf.Max(size.extents.x, size.extents.z) * .9f, size.center);
                    }
                }
                if (!fixedExpeditionPlace)
                {
                    var position = world.Definition.refuge + new Vector3(-7,0,3);
                    if (UnityEngine.AI.NavMesh.SamplePosition(position,out var hit,2,UnityEngine.AI.NavMesh.AllAreas))
                        target.transform.position = hit.position;
                }
                break;
            }
        }
        public WorldClickTarget NearestInteraction
        {
            get
            {
                if(targets==null||world==null||world.Hero==null)return null;
                WorldClickTarget nearest=null;float distance=float.MaxValue;
                foreach(var t in targets)
                {
                    if(t==null||!t.isActiveAndEnabled||!t.InRange(world.Hero.transform))continue;
                    float d=(t.transform.position-world.Hero.transform.position).sqrMagnitude;
                    if(d<distance){distance=d;nearest=t;}
                }
                foreach(var t in WorldClickTarget.Extras)
                {
                    if(t==null||!t.isActiveAndEnabled||!t.InRange(world.Hero.transform))continue;
                    float d=(t.transform.position-world.Hero.transform.position).sqrMagnitude;
                    if(d<distance){distance=d;nearest=t;}
                }
                return nearest;
            }
        }
        public bool TryInteractNearest(){var nearest=NearestInteraction;return nearest!=null&&nearest.TryUse(world.Hero.transform);}
        public string Hint {get{var nearest=NearestInteraction;return nearest!=null?"F · "+nearest.Label:world.RefugeDistance<5?"F · Descansar no refúgio":"";}}
        public void TalkStory()
        {
            var journey=world.Journey;
            int index=journey.NearestPoint();
            var inventory=world.GetComponent<RegionalInventory>();
            if(index>=0&&journey.Definition.points[index].interaction==RegionalInteraction.Artificer&&inventory?.Service!=null)
            {
                string heroId=world.Hero.Current.heroId;
                if(!inventory.Service.Profile.starterGranted.Contains(heroId))
                {
                    inventory.Service.GrantStarterWeapon(heroId);
                    Notice="Daro · "+inventory.Service.Message;
                    return;
                }
            }
            if(!journey.Accepted&&index>=0&&journey.Definition.points[index].interaction==RegionalInteraction.Cartographer){ journey.Offer(); FindFirstObjectByType<RegionalWorldHud>()?.OpenStoryDialogue(); return; }
            else journey.Interact();
            Notice=journey.Notice;
        }
        public void AcceptStoryOffer()
        {
            world.Journey.AcceptOffer();
            Notice=world.Journey.Notice;
        }
        public void OpenShop()
        {
            var hud=FindFirstObjectByType<RegionalWorldHud>();
            if(hud!=null)hud.OpenShop();
        }
        public void Rest(){world.Hero.Health.Restore();Notice="Fonte das Marés: vida restaurada.";}
        public void Mentor() => Speak("Luma: equipe sua arma e experimente os ataques no alvo de treino. Tab alterna entre Normal e Pesado.");
        public void Explore()=>BeginTravel("CostaAto1");
        // The scene's hall target calls this (its click event): the room of the explorations.
        public void OpenExpeditions()=>FindFirstObjectByType<RegionalWorldHud>()?.OpenExploracoes();
        void BeginTravel(string scene)
        {
            if(travelling || world==null || !world.Hero.Health.IsAlive) return;
            // A place that is not in the game anymore (the old coast): do nothing, instead of trying again every frame.
            if(!Application.CanStreamedLevelBeLoaded(scene)) return;
            travelling=true;
            world.Hero.GetComponent<ArenaInput>().Desktop?.Cancel();
            world.Hero.GetComponent<ArenaInput>().BlockCommands(true);
            StartCoroutine(Travel(scene));
        }
        IEnumerator Travel(string scene)
        {
            var curtain=new GameObject("TownTravelFade",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
            curtain.transform.SetParent(transform,false);
            var canvas=curtain.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            var panel=new GameObject("Curtain",typeof(RectTransform),typeof(Image));panel.transform.SetParent(curtain.transform,false);
            var rect=(RectTransform)panel.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            panel.GetComponent<Image>().color=Color.black;
            var group=curtain.GetComponent<CanvasGroup>();group.alpha=0;
            float elapsed=0;
            while(elapsed<.28f){elapsed+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(elapsed/.28f);yield return null;}
            var load=SceneManager.LoadSceneAsync(scene);
            if(load==null){Destroy(curtain);travelling=false;world.Hero.GetComponent<ArenaInput>().BlockCommands(false);yield break;}
            while(!load.isDone)yield return null;
        }
    }
}
