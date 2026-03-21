using System.Collections.Generic;
using Verse;

namespace TempProject
{
    public class CEOGodTerminateFlightExtension : DefModExtension
    {
        public float apexPositionPercent = 0.55f;
        public float apexHeight = 2.8f;
        public float ascentDrawSize = 3.6f;
        public float descentDrawSize = 3.6f;
        public float ascentRotationOffset;
        public float descentRotationOffset;
        public List<string> ascentFramePaths;
        public List<string> descentFramePaths;
    }
}
