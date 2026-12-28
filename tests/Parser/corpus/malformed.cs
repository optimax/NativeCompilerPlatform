namespace Corpus.Malformed
{
    public class MissingBrace
    {
        public void Method(
        {
            var x = ;
            if (x > ) { }
            string s = "unterminated;
            int[] a = { 1, 2, ;
            return 42
        }

        public int Property { get; set
        private void @class() { }
        public void Stray() { } }
    }

    public class Incomplete :
    {
        int field = 1 +;
        public static operator +(Incomplete a, Incomplete b) => a;
    }
