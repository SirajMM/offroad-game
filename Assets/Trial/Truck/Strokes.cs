namespace Offroad.Trial
{
    /// <summary>
    /// A type face of our own, of straight strokes: no font is used. Four figures for each stroke, from x, y to x, y on a grid 4 wide and 6
    /// high that counts from the lower left. Read by the generator for signs that never change and by the display in the cab.
    /// </summary>
    public static class Strokes
    {
        public static string Of(char c)
        {
            switch (c)
            {
                case 'A': return "00042644400404264303";
                case 'B': return "0006063636454544443303333342424141303000";
                case 'C': return "460606000040";
                case 'D': return "000606262644444242202000";
                case 'E': return "4606060000400333";
                case 'F': return "460606000333";
                case 'G': return "46060600004040434323";
                case 'H': return "000640460343";
                case 'I': return "2026";
                case 'K': return "000602461340";
                case 'L': return "06000040";
                case 'M': return "0006062323464640";
                case 'N': return "000606404046";
                case 'O': case '0': return "0006064646404000";
                case 'P': return "0006064646434303";
                case 'R': return "00060646464343032340";
                case 'S': case '5': return "46060603034343404000";
                case 'T': return "06462620";
                case 'U': return "060000404046";
                case 'V': return "06202046";
                case 'W': return "0610102323303046";
                case 'X': return "00460640";
                case '1': return "26201526";
                case '2': return "06464643430303000040";
                case '3': return "0646464040000343";
                case '4': return "060303434640";
                case '6': return "46060600004040434303";
                case '7': return "06464620";
                case '8': return "00060646464040000343";
                case '9': return "43030306064646404000";
                case '/': return "0046";
                case 'Y': return "062346232320";
                case '.': return "2021";
                case '-': return "1333";
                case '%': return "004605063031";
            }
            return "";
        }
    }
}
