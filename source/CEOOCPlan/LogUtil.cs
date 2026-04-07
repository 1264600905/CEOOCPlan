using Verse;

namespace CEOOCPlan
{
    public static class LogUtil
    {
        private const string Prefix = "[CEOOCPlan]";

        private static bool Enabled => CEOOCPlanMod.settings?.enableLog ?? false;

        public static void Message(string msg)
        {
            if (!Enabled)
            {
                return;
            }

            Log.Message(Prefix + " " + msg);
        }

        public static void Message(string className, string msg)
        {
            if (!Enabled)
            {
                return;
            }

            Log.Message($"{Prefix} [{className}] {msg}");
        }

        public static void Warning(string msg)
        {
            if (!Enabled)
            {
                return;
            }

            Log.Warning(Prefix + " " + msg);
        }

        public static void Warning(string className, string msg)
        {
            if (!Enabled)
            {
                return;
            }

            Log.Warning($"{Prefix} [{className}] {msg}");
        }

        public static void Error(string msg)
        {
            Log.Error(Prefix + " " + msg);
        }

        public static void Error(string className, string msg)
        {
            Log.Error($"{Prefix} [{className}] {msg}");
        }
    }
}
