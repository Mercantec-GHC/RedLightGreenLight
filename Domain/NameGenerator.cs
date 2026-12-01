namespace Domain
{
    public static class NameGenerator
    {
        private static readonly string[] Adjectives =
        {
            "Sneaky", "Wobbly", "Sleepy", "Grumpy", "Fluffy", "Speedy", "Clumsy", "Sassy",
            "Jiggly", "Cheeky", "Dizzy", "Fancy", "Soggy", "Spicy", "Bouncy", "Frozen",
            "Giggly", "Hungry", "Lazy", "Mighty", "Noisy", "Shy", "Silly", "Wiggly"
        };

        private static readonly string[] Nouns =
        {
            "Potato", "Penguin", "Noodle", "Llama", "Pickle", "Waffle", "Sloth", "Banana",
            "Goose", "Taco", "Hamster", "Muffin", "Walrus", "Nugget", "Platypus", "Meatball",
            "Turtle", "Pancake", "Capybara", "Dumpling", "Raccoon", "Burrito", "Moose", "Snail"
        };

        private static readonly string[] Names = Adjectives.SelectMany(adjective => Nouns.Select(noun => $"{adjective} {noun}")).ToArray();

        public static string Generate(IEnumerable<string> namesInUse)
        {
            var available = Names.Except(namesInUse).ToArray();
            
            if (available.Length == 0)
            {
                throw new InvalidOperationException("All player names are in use.");
            }

            return available[Random.Shared.Next(available.Length)];
        }
    }
}
