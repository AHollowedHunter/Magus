using Magus.Data.Models.Stratz.Types;
using System.Text.Json.Serialization;

namespace Magus.Data.Models.Stratz.Results;

public record StatsRecentResult
{
    public PlayerType Player { get; init; }

    public record PlayerType
    {
        public IEnumerable<MatchGroupBySteamIdType> MatchGroupBySteamId { get; init; }

        public IEnumerable<MatchGroupByHeroType> MatchGroupByHero { get; init; }

        public SteamAccountType SteamAccount { get; init; }

        public IList<MatchType> Matches { get; init; }

        [JsonPropertyName("LastMatch")]
        public IEnumerable<MatchType> LastMatchResult { get; init; }

        [JsonIgnore]
        public MatchType? LastMatch => Matches.FirstOrDefault();

        public record MatchGroupBySteamIdType : MatchGroupByType
        {
        }

        public record MatchGroupByHeroType : MatchGroupByType
        {
            public int HeroId { get; init; }
            
            public long LastMatchDateTime  { get; init; }
        }

        public record SteamAccountType
        {
            public string Name        { get; init; }
            public string Avatar      { get; init; }
            public bool   IsAnonymous { get; init; }
        }

        public record MatchType
        {
            public long Id              { get; init; }
            public int  DurationSeconds { get; init; }
            public long EndDateTime     { get; init; }

            [JsonConverter(typeof(JsonStringEnumConverter))]
            public MatchAnalysisOutcome? AnalysisOutcome { get; init; }

            public IEnumerable<MatchPlayerType> Players { get; init; }

            public enum MatchAnalysisOutcome
            {
                NONE,
                STOMPED,
                COMEBACK,
                CLOSE_GAME
            }

            public record MatchPlayerType
            {
                public bool             IsVictory           { get; init; }
                public int              HeroId              { get; init; }
                public short            Kills               { get; init; }
                public short            Deaths              { get; init; }
                public short            Assists             { get; init; }
                public int              Networth            { get; init; }
                public int              Level               { get; set; }
                public short            ExperiencePerMinute { get; init; }
                public short            GoldPerMinute       { get; init; }
                public MatchPlayerAward Award               { get; init; }

                public enum MatchPlayerAward
                {
                    NONE,
                    MVP,
                    TOP_CORE,
                    TOP_SUPPORT,
                }
            }
        }
    }
}
