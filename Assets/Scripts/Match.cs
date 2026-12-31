using System;

namespace KickAndBall
{
    public enum Result
    {
        Ball, Strike, Foul, GroundOut, FlyOut, Single,
        Double, Triple, HomeRun, Walk, Strikeout
    }

    public readonly struct PlayMark21
    {
        public readonly int Order, Inning, Runs;
        public readonly bool Top;
        public readonly Result Result;

        internal PlayMark21(int order, int inning, bool top, Result result, int runs)
        {
            Order = order;
            Inning = inning;
            Top = top;
            Result = result;
            Runs = runs;
        }
    }

    /// <summary>
    /// Nine innings. The kicker bats away, the pitcher defends at home. One Auto call consumes a teammate's
    /// or opponent's plate appearance. One Play call consumes a player's pitch.
    /// Results are independent of frame rate, time, FX, and Unity's RNG.
    /// </summary>
    public sealed class Match
    {
        public int Inning { get; private set; } = 1;
        public bool Top { get; private set; } = true;
        public bool Done { get; private set; }
        public int Outs { get; private set; }
        public int Balls { get; private set; }
        public int Strikes { get; private set; }
        public int Bases { get; private set; } // first = 1, second = 2, third = 4
        public int Away { get; private set; }
        public int Home { get; private set; }
        public int Order => Top ? awayOrder : homeOrder;
        public enum Role { Kicker, Starter, Middle, Closer }
        public Role Assignment { get; private set; }
        public bool OnStaff => Assignment != Role.Kicker;
        public bool MyBat => !OnStaff && !Done && Top && Order == playerOrder;
        public bool MyPitch => !Done && Top && (
            Assignment == Role.Starter && Inning <= 2 ||
            Assignment == Role.Middle && Inning == 6 ||
            Assignment == Role.Closer && Inning == 9);
        public bool Mine => MyBat || MyPitch;
        public int Ours => OnStaff ? Home : Away;
        public int Theirs => OnStaff ? Away : Home;
        public int Pitches { get; private set; }
        public int Faced { get; private set; }
        public int Retired { get; private set; }
        public int Ks { get; private set; }
        public int Allowed { get; private set; }
        public int Walked { get; private set; }
        public int Conceded { get; private set; }
        public int CleanFrames { get; private set; }
        public int PeakStreak { get; private set; }
        public int StrikeRun { get; private set; }
        public bool JustClean { get; private set; }
        int inFrame;

        // Unplayed halves stay at -1, including a skipped bottom of the ninth.
        public readonly int[] AwayRuns = new int[9];
        public readonly int[] HomeRuns = new int[9];

        public int PA { get; private set; }
        public int AB { get; private set; }
        public int Hits { get; private set; }
        public int HR { get; private set; }
        public int RBI { get; private set; }
        public int Runs { get; private set; }

        // Snapshot lets the caller show the completed play after a side change.
        public int LastRuns { get; private set; }
        public int LastRbi { get; private set; }
        public int LastOrder { get; private set; }
        public int LastInning { get; private set; }
        public bool LastTop { get; private set; }
        public int LastBases { get; private set; }
        public int LastOuts { get; private set; }

        // Batting-order IDs belong to the attacking side (Top or LastTop).
        // Replaying the pitch journal reconstructs these alongside the masks.
        private readonly int[] runners = new int[3], lastRunners = new int[3];
        private readonly int[] scorers = new int[4];
        public int RunnerAt(int baseNo) => baseNo >= 1 && baseNo <= 3 ? runners[baseNo - 1] : 0;
        public int LastRunnerAt(int baseNo) => baseNo >= 1 && baseNo <= 3 ? lastRunners[baseNo - 1] : 0;
        public int LastScorer(int zeroBasedIndex) =>
            zeroBasedIndex >= 0 && zeroBasedIndex < LastRuns ? scorers[zeroBasedIndex] : 0;

        // Completed appearances, newest first. Order 0 denotes an empty slot.
        private readonly PlayMark21[] recent21 = new PlayMark21[3], personal21 = new PlayMark21[4];
        public PlayMark21 Recent21(int offset) =>
            offset >= 0 && offset < recent21.Length ? recent21[offset] : default;
        public PlayMark21 Personal21(int offset) =>
            offset >= 0 && offset < personal21.Length ? personal21[offset] : default;

        private static void PushMark21(PlayMark21[] history, PlayMark21 mark)
        {
            for (int i = history.Length - 1; i > 0; --i) history[i] = history[i - 1];
            history[0] = mark;
        }

        private int awayOrder = 1, homeOrder = 1;
        private readonly int playerOrder;
        public int PlayerOrder => OnStaff ? 0 : playerOrder;
        public int PlayerBase => playerBase;
        private int playerBase; // same bit representation as Bases, 0 when off field
        private uint random;
        private bool oneAtBat;
        // Only the active official match keeps an input journal. A completed
        // auto result is tagged separately and must match on reconstruction.
        private System.Text.StringBuilder journal;
        internal string Tape => journal?.ToString();
        internal void StartJournal(){journal=new System.Text.StringBuilder(128);}
        internal static Match Replay(int seed, Role role, int seat, string tape){
            if(tape==null||tape.Length>65536||seat<1||seat>9||(uint)role>3)return null;
            var a=role==Role.Kicker?new Match(seed,seat):Pitching(seed,role);
            a.StartJournal();
            foreach(char c in tape){
                if(a.Done)return null;
                bool direct=c>='a'&&c<='z';
                int value=c-(direct?'a':'A');
                if(direct!=a.Mine||value<0||value>(int)(direct?Result.HomeRun:Result.Strikeout))return null;
                if(direct)a.Play((Result)value);
                else a.Auto();
                if(a.journal[a.journal.Length-1]!=c)return null;
            }
            return a;
        }

        public Match(int seed) : this(seed, 4) { }

        public Match(int seed, int battingOrder)
        {
            if (battingOrder < 1 || battingOrder > 9)
                throw new ArgumentOutOfRangeException(nameof(battingOrder));
            playerOrder = battingOrder;
            random = unchecked((uint)seed);
            for (int i = 0; i < 9; ++i) AwayRuns[i] = HomeRuns[i] = -1;
            AwayRuns[0] = 0;
        }

        public static Match Pitching(int seed, Role role, bool protect = false)
        {
            if (role != Role.Starter && role != Role.Middle && role != Role.Closer)
                throw new ArgumentOutOfRangeException(nameof(role));
            if (protect && role != Role.Closer) throw new ArgumentException(nameof(protect));
            var a = new Match(seed) { Assignment = role, oneDefence = protect };
            if (!protect) return a;
            a.Inning = 9;
            a.Away = 2; a.Home = 3;
            for (int i = 0; i < 8; ++i) a.AwayRuns[i] = a.HomeRuns[i] = 0;
            a.AwayRuns[4] = a.Away; a.HomeRuns[5] = a.Home;
            a.AwayRuns[8] = 0;
            return a;
        }
        private bool oneDefence;

        // One standalone late-game at bat. The same scorekeeper handles count,
        // runners and RBI, but the caller judges this one appearance, not a win.
        public static Match Rally(int trial)
        {
            if (trial < 1 || trial > 3) throw new ArgumentOutOfRangeException(nameof(trial));
            var a = new Match(197 + trial) {
                Inning = 9, Top = true, Outs = 2, awayOrder = 4, oneAtBat = true,
                Away = trial == 2 ? 1 : 2, Home = trial == 3 ? 5 : 2,
                Bases = trial == 1 ? 4 : trial == 2 ? 6 : 7
            };
            // The challenge starts with the most recent hitters ahead of #4.
            int order = a.Order;
            for (int i = 0; i < 3; ++i)
                if ((a.Bases & (1 << i)) != 0) a.runners[i] = --order;
            for (int i = 0; i < 8; ++i) a.AwayRuns[i] = a.HomeRuns[i] = 0;
            a.AwayRuns[4] = a.Away; a.HomeRuns[5] = a.Home;
            a.AwayRuns[8] = 0;
            return a;
        }

        public Result Auto()
        {
            if (Done || Mine) throw new InvalidOperationException("No automatic turn pending.");
            // Rates are game tuning values per 1,000 completed appearances.
            int slot = Order;
            int roll = NextThousand();
            int homer = slot >= 3 && slot <= 5 ? 49 : 24;
            int hit = slot <= 5 ? 274 : 238;
            Result result;
            if (roll < homer) result = Result.HomeRun;
            else if (roll < homer + 7) result = Result.Triple;
            else if (roll < homer + 62) result = Result.Double;
            else if (roll < hit) result = Result.Single;
            else if (roll < hit + (slot <= 2 ? 94 : 79)) result = Result.Walk;
            else if (roll < 535) result = Result.Strikeout;
            else if (roll < 775) result = Result.GroundOut;
            else result = Result.FlyOut;
            return Resolve(result);
        }

        public Result Play(Result input)
        {
            if (!Mine) throw new InvalidOperationException("No player pitch pending.");
            if ((uint)input > (uint)Result.HomeRun)
                throw new ArgumentOutOfRangeException(nameof(input));
            return Resolve(input);
        }

        private Result Resolve(Result result)
        {
            if(journal!=null)journal.Append((char)((Mine?'a':'A')+(int)result));
            bool defending = MyPitch;
            if (defending) ++Pitches;
            LastInning = Inning;
            LastTop = Top;
            LastOrder = Order;
            LastBases = Bases;
            Array.Copy(runners, lastRunners, runners.Length);
            LastOuts = Outs;
            LastRuns = LastRbi = 0;

            switch (result)
            {
                case Result.Foul:
                    if (Strikes < 2) ++Strikes;
                    return Result.Foul;
                case Result.Strike:
                    if (++Strikes < 3) return Result.Strike;
                    result = Result.Strikeout;
                    break;
                case Result.Ball:
                    if (++Balls < 4) return Result.Ball;
                    result = Result.Walk;
                    break;
            }

            Balls = Strikes = 0;
            if (MyBat)
            {
                ++PA;
                if (result != Result.Walk) ++AB;
                if (result >= Result.Single && result <= Result.HomeRun) ++Hits;
                if (result == Result.HomeRun) ++HR;
            }

            // Simplified kickball: a hit advances everyone by its value, a
            // walk only advances forced runners. No tags or sacrifice plays.
            switch (result)
            {
                case Result.Walk: result = Advance(1, true); break;
                case Result.Single: result = Advance(1, false); break;
                case Result.Double: result = Advance(2, false); break;
                case Result.Triple: result = Advance(3, false); break;
                case Result.HomeRun: result = Advance(4, false); break;
                default: ++Outs; break;
            }

            // On a walk-off, only the winning run counts unless it is a homer.
            if (!Top && Inning == 9 && result != Result.HomeRun)
                LastRuns = Math.Min(LastRuns, Away - Home + 1);
            LastRbi = LastRuns;
            // Use the awarded result before advancing the order or changing sides.
            var mark = new PlayMark21(LastOrder, LastInning, LastTop, result, LastRuns);
            PushMark21(recent21, mark);
            if (MyBat)
            {
                RBI += LastRbi;
                PushMark21(personal21, mark);
            }
            if (defending)
            {
                ++Faced;
                ++inFrame;
                StrikeRun = result == Result.Strikeout ? StrikeRun + 1 : 0;
                PeakStreak = Math.Max(PeakStreak, StrikeRun);
                JustClean = Outs == 3 && inFrame == 3;
                if (JustClean) ++CleanFrames;
                if (Outs == 3) inFrame = 0;
                if (result == Result.Strikeout) ++Ks;
                if (result == Result.Walk) ++Walked;
                else if (result >= Result.Single && result <= Result.HomeRun) ++Allowed;
                else ++Retired;
                Conceded += LastRuns;
            }
            if (Top)
            {
                Away += LastRuns;
                AwayRuns[Inning - 1] += LastRuns;
                awayOrder = awayOrder % 9 + 1;
            }
            else
            {
                Home += LastRuns;
                HomeRuns[Inning - 1] += LastRuns;
                homeOrder = homeOrder % 9 + 1;
            }

            bool walkOff = !Top && Home > Away;
            bool noReplyNeeded = Outs == 3 && (!Top || Home > Away);
            if (Outs == 3)
            {
                Bases = playerBase = 0;
                Array.Clear(runners, 0, runners.Length);
            }
            if (oneAtBat || oneDefence && Outs == 3 || Inning == 9 && (walkOff || noReplyNeeded))
            {
                Done = true; // End of the specified appearance or the regular game.
            }
            else if (Outs == 3)
            {
                Outs = 0;
                Top = !Top;
                if (Top)
                {
                    ++Inning;
                    AwayRuns[Inning - 1] = 0;
                }
                else HomeRuns[Inning - 1] = 0;
            }
            return result;
        }

        // 0 starts at the plate, 1..3 on the bags. Return 4 for home.
        // Use the awarded result for a shortened walk-off hit.
        public static int RunnerDestination(int baseNo, int occupied, Result result)
        {
            if (baseNo < 0 || baseNo > 3 || occupied < 0 || occupied > 7) return 0;
            if (baseNo > 0 && (occupied & (1 << (baseNo - 1))) == 0) return 0;
            if (result == Result.Walk)
            {
                // Force only the uninterrupted chain starting at first.
                int chain = (1 << baseNo) - 1;
                return (occupied & chain) == chain ? baseNo + 1 : baseNo;
            }
            if (result >= Result.Single && result <= Result.HomeRun)
                return Math.Min(4, baseNo + 1 + (int)result - (int)Result.Single);
            return baseNo;
        }

        private Result Advance(int steps, bool forcedOnly)
        {
            // On a non-homer walk-off the ball dies at the decisive crossing.
            // Don't silently discard later runners by advancing extra bases.
            if(!Top && Inning==9 && steps>1 && steps<4){
                for(int leg=1;leg<steps;leg++){
                    int scored=0;
                    for(int departed=(Bases<<leg)>>3;departed!=0;departed>>=1)scored+=departed&1;
                    if(Home+scored>Away){steps=leg;break;}
                }
            }
            Result awarded = forcedOnly ? Result.Walk : steps == 1 ? Result.Single :
                steps == 2 ? Result.Double : steps == 3 ? Result.Triple : Result.HomeRun;
            // Lead runner first, kicker last. Derive occupancy, credit and
            // scoring order from the same destinations the camera can query.
            Bases = playerBase = 0;
            Array.Clear(runners, 0, runners.Length);
            for (int from = 3; from >= 0; --from)
            {
                int id = from == 0 ? LastOrder : LastRunnerAt(from);
                if (id == 0) continue;
                int to = RunnerDestination(from, LastBases, awarded);
                bool mine = Top && !OnStaff && id == playerOrder;
                if (to == 4)
                {
                    scorers[LastRuns++] = id;
                    if (mine) ++Runs;
                }
                else
                {
                    runners[to - 1] = id;
                    int bit = 1 << (to - 1);
                    Bases |= bit;
                    if (mine) playerBase = bit;
                }
            }
            return awarded;
        }

        private int NextThousand()
        {
            // Integer mixing avoids System.Random sequence differences between runtimes.
            unchecked
            {
                random += 0x9E3779B9u;
                uint x = random;
                x = (x ^ (x >> 16)) * 0x7FEB352Du;
                x = (x ^ (x >> 15)) * 0x846CA68Bu;
                return (int)((x ^ (x >> 16)) % 1000u);
            }
        }
    }
}
