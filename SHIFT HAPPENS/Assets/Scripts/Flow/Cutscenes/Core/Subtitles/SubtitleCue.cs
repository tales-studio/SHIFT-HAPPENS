namespace ShiftHappens.Cutscenes
{
    public readonly struct SubtitleCue
    {
        public double Start { get; }
        public double End { get; }
        public string Text { get; }

        public double Duration => End - Start;

        public SubtitleCue(double start, double end, string text)
        {
            Start = start;
            End = end;
            Text = text;
        }

        public bool IsShownAt(double time) => time >= Start && time < End;
    }
}
