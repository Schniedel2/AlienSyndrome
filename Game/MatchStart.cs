namespace VoidRelay;

internal abstract record MatchStart(int HumanCount)
{
    public sealed record Campaign(int HumanCount, int Mission) : MatchStart(HumanCount);
    public sealed record Horde(int HumanCount, int Bots, HordeFront Front) : MatchStart(HumanCount);

    public sealed record Arena : MatchStart
    {
        private readonly int[] teams;
        public DeathmatchMode Rules { get; }
        public ArenaKind Map { get; }
        public int FighterCount { get; }

        private Arena(int humans, DeathmatchMode rules, ArenaKind map, int[] teams) : base(humans)
        {
            Rules = rules;
            Map = map;
            FighterCount = teams.Length;
            this.teams = teams;
        }

        public int TeamFor(int slot) => teams[slot];

        public static Arena? Resolve(int humans, DeathmatchMode rules, ArenaKind map, int fighters,
            IReadOnlyList<int> assignments)
        {
            if (humans is < 1 or > Input.PadCount)
                return null;

            int total = DeathmatchRules.FighterCount(rules, fighters, humans);
            var teams = new int[total];
            if (DeathmatchRules.IsTeamMode(rules))
            {
                if (assignments.Count < total)
                    return null;
                for (int i = 0; i < total; i++)
                {
                    if (assignments[i] is not (0 or 1))
                        return null;
                    teams[i] = assignments[i];
                }
                if (teams.Count(team => team == DeathmatchRules.Defenders) != DeathmatchRules.BlueTeamSize(rules, total))
                    return null;
            }
            return new Arena(humans, rules, ArenaRules.Normalize(map, rules), teams);
        }
    }
}
