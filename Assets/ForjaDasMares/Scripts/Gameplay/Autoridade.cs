namespace ForjaDasMares
{
    // The one door for every decision that will belong to the server (Fabricio, 02/12/2026: "deixe tudo no gatilho para o
    // servidor"). Today the game runs on the player's device and these rolls happen here; when the server exists, only
    // this file changes: the Forge roll, the drops (items, stones, gold) and their random numbers come from it. Gold,
    // XP and the bag already change only through ProfileService transactions, the other half of the door.
    public static class Autoridade
    {
        static readonly System.Random sorteio = new System.Random();
        // Random numbers for drops and loot.
        public static System.Random Sorteio => sorteio;
        // One roll from 0 to 100 (the Forge compares it with the chance shown on screen).
        public static float Rolar100() => (float)(sorteio.NextDouble() * 100.0);
    }
}
