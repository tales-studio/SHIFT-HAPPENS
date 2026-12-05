using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public sealed class CutsceneHandle : CustomYieldInstruction
    {
        public Cutscene Cutscene { get; }
        public bool IsDone { get; private set; }
        public CutsceneResult Result { get; private set; }

        public override bool keepWaiting => !IsDone;

        public CutsceneHandle(Cutscene cutscene)
        {
            Cutscene = cutscene;
        }

        public static CutsceneHandle Failed(Cutscene cutscene)
        {
            CutsceneHandle handle = new CutsceneHandle(cutscene);
            handle.Complete(CutsceneResult.Failed);
            return handle;
        }

        public void Complete(CutsceneResult result)
        {
            if (IsDone) return;

            Result = result;
            IsDone = true;
        }
    }
}
