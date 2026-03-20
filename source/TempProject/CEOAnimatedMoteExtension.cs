using System.Collections.Generic;
using Verse;

namespace TempProject
{
    public class CEOAnimatedMoteExtension : DefModExtension
    {
        public List<string> framePaths = new List<string>();
        public float fps = 16f;
        public float drawSize = 3f;
        public bool loop;
    }
}
