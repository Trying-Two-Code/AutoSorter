namespace Core.Sorter.Settings
{
    public class Settings()
    {
        public bool running { get; set; } = true;
        public int promptUserAmm { get; set; } = 50;
        public bool muted { get; set; } = false;
        public DateTime haltRuleMadePromptsUntil { get; set; } = DateTime.MinValue;
        public DateTime haltRuleExecutedPromptsUntil { get; set; } = DateTime.MinValue;

        public bool ruleMadePromptsHalted
        {
            get
            {
                return haltRuleMadePromptsUntil > DateTime.Now;
            }
        }

        public bool ruleExecutedPromptsHalted
        {
            get
            {
                return haltRuleExecutedPromptsUntil > DateTime.Now;
            }
        }

        public static GetSettingsTask NullSettingsTask
        {
            get
            {
                return (object _, EventArgs _) => { return null; };
            }
        }
    }
}
