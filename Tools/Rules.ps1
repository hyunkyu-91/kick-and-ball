param([ValidateRange(1,100000)][int]$Games = 5000)
$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../Assets/Scripts/Match.cs') -Raw -Encoding utf8
$checks = @'
namespace KickAndBall
{
    public static class MatchChecks
    {
        static Result Send(Match m,Result input)
        {
            if(input==Result.Strikeout){m.Play(Result.Strike);m.Play(Result.Strike);return m.Play(Result.Strike);}
            if(input==Result.Walk){for(int i=0;i<3;++i)m.Play(Result.Ball);return m.Play(Result.Ball);}
            return m.Play(input);
        }

        static void Check(bool ok, string step)
        {
            if (!ok) throw new Exception(step);
        }

        static void Reject(Action bad)
        {
            try { bad(); }
            catch (InvalidOperationException) { return; }
            throw new Exception("accepted wrong turn or a finished game");
        }

        static void PitchTests()
        {
            var game = new Match(512, 1);
            Reject(() => game.Auto());
            for (int i = 0; i < 3; ++i) Check(game.Play(Result.Ball) == Result.Ball, "early ball");
            Check(game.Balls == 3 && game.PA == 0, "pitch state");
            game.Play(Result.Strike);
            for (int i = 0; i < 10; ++i) game.Play(Result.Foul);
            Check(game.Strikes == 2 && game.Balls == 3 && game.PA == 0 && game.Mine, "two-strike fouls");
            Check(game.Play(Result.Ball) == Result.Walk, "four balls");
            Check(game.Balls == 0 && game.Strikes == 0 && game.Bases == 1 && game.AB == 0 && game.PA == 1, "walk");
            Reject(() => game.Play(Result.Strike));
            while (!game.Mine) game.Auto();
            game.Play(Result.Strike);
            game.Play(Result.Foul);
            Check(game.Play(Result.Strike) == Result.Strikeout, "third strike");
            Check(game.AB == 1 && game.PA == 2 && game.Strikes == 0, "K");
            var other = new Match(512);
            while (!other.Mine) other.Auto();
            other.Play(Result.GroundOut);
            Check(!other.Done && other.PA == 1 && other.Outs == (other.LastOuts + 1) % 3, "first out ended game");
            while (!other.Mine) other.Auto();
            Check(other.Mine && !other.Done, "second appearance");
        }

        public static string Run(int games)
        {
            PitchTests();
            var report = new System.Text.StringBuilder();
            int walkOffHR = 0, walkOffHit = 0, loadedWalk = 0, grandSlam = 0, hold = 0, tied = 0;
            int[] outcomes = new int[11];
            int[] coverage = new int[8];
            var sample = new bool[8];
            foreach (int number in new[]{1,4,9})
            {
                int totalPA = 0, totalAway = 0, totalHome = 0, min = 99, max = 0;
                for (int seed = 0; seed < games; ++seed)
                {
                    var m = new Match(seed, number);
                    var replay = new Match(seed, number);
                    // Runner identities and a queue of forced runners form an independent oracle.
                    int[] bag = new int[4];
                    int myRuns = 0, myRbi = 0, myAB = 0, myPA = 0, myHits = 0, myHR = 0;
                    int away = 0, home = 0, half = 0, outs = 0, plate = 0;
                    int[] order = { 1, 1 };
                    while (!m.Done)
                    {
                        int side = half % 2;
                        int kicker = order[side];
                        bool player = side == 0 && kicker == number;
                        Check(++plate < 220 && m.Mine == player && m.Order == kicker && m.Outs == outs, "turn");
                        Check(m.Inning == 1 + half / 2 && m.Top == (side == 0), "half skipped");
                        int before = m.Bases;
                        if (player && number == 4 && myPA == 0 && !sample[before])
                        {
                            sample[before] = true;
                            report.AppendLine("seed=" + seed + " first PA #" + number + " inning=" + m.Inning +
                                " outs=" + outs + " bases=" + before + " score=" + away + "-" + home);
                        }
                        // Deterministic manual outcomes, including first-pitch outs.
                        Result input = (Result)(3 + (seed * 5 + myPA * 3) % 8);
                        Result r = player ? Send(m,input) : m.Auto();
                        Result clone = player ? Send(replay,input) : replay.Auto();
                        Check(r == clone && m.Bases == replay.Bases && m.Done == replay.Done, "replay");
                        Check(m.LastInning == 1 + half / 2 && m.LastTop == (side == 0) &&
                              m.LastOrder == kicker && m.LastOuts == outs && m.LastBases == before, "snapshot");
                        outcomes[(int)r]++;
                        coverage[before]++;
                        bool hit = r >= Result.Single && r <= Result.HomeRun;
                        if (player)
                        {
                            myPA++;
                            if (r != Result.Walk) myAB++;
                            if (hit) myHits++;
                            if (r == Result.HomeRun) myHR++;
                        }
                        int scored = 0;
                        if (r == Result.Walk)
                        {
                            int forced = kicker;
                            for (int b = 1; b <= 3 && forced != 0; ++b)
                            {
                                int held = bag[b];
                                bag[b] = forced;
                                forced = held;
                            }
                            if (forced != 0)
                            {
                                scored++;
                                loadedWalk++;
                                if (side == 0 && forced == number) myRuns++;
                            }
                        }
                        else if (hit)
                        {
                            int distance = (int)r - (int)Result.Single + 1;
                            if(half==17 && distance<4){
                                int potential=0;
                                for(int baseNo=3;baseNo>3-distance;--baseNo){
                                    if(bag[baseNo]!=0)potential++;
                                    if(home+potential>away){Check(distance==4-baseNo, "walk-off credit exceeds decisive crossing");break;}
                                }
                            }
                            bag[0] = kicker;
                            for (int b = 3; b >= 0; --b)
                            {
                                if (bag[b] == 0) continue;
                                if (b + distance > 3)
                                {
                                    if (half != 17 || home + scored <= away || distance == 4) scored++;
                                    if (side == 0 && bag[b] == number) myRuns++;
                                }
                                else bag[b + distance] = bag[b];
                                bag[b] = 0;
                            }
                            if (scored == 4) grandSlam++;
                        }
                        else outs++;
                        if (player) myRbi += scored;
                        if (side == 0) away += scored;
                        else home += scored;
                        Check(m.Away == away && m.Home == home && m.LastRuns == scored && m.LastRbi == scored, "score");
                        Check(m.Runs == myRuns && m.RBI == myRbi && m.HR == myHR &&
                              m.Hits == myHits && m.PA == myPA && m.AB == myAB, "player stats");
                        order[side] = kicker % 9 + 1;
                        if (half == 17 && home > away)
                        {
                            Check(m.Done, "late walk-off");
                            if (r == Result.HomeRun) ++walkOffHR;
                            else ++walkOffHit;
                        }
                        else if (outs == 3)
                        {
                            if (half == 16 && home > away)
                            {
                                Check(m.Done && m.HomeRuns[8] == -1, "skipped bottom ninth");
                                hold++;
                            }
                            else Check(m.Done == (half == 17), "inning end");
                            half++;
                            outs = 0;
                            Array.Clear(bag, 0, 4);
                        }
                        else Check(!m.Done, "premature finish");
                        int mask = 0;
                        for (int b = 1; b <= 3; ++b) if (bag[b] != 0) mask |= 1 << (b - 1);
                        Check(m.Bases == mask, "runner destinations");
                    }
                    if (away == home) tied++;
                    Reject(() => m.Auto());
                    Reject(() => m.Play(Result.HomeRun));
                    Check(m.Inning == 9 && !m.Mine && myPA >= 3, "end");
                    int a = 0, h = 0;
                    for (int inning = 0; inning < 9; ++inning)
                    {
                        Check(m.AwayRuns[inning] >= 0 && (m.HomeRuns[inning] >= 0 ||
                              (inning == 8 && m.Top && home > away)), "unplayed slot");
                        a += m.AwayRuns[inning];
                        h += Math.Max(0, m.HomeRuns[inning]);
                    }
                    Check(a == away && h == home, "line score");
                    min = Math.Min(min, myPA); max = Math.Max(max, myPA);
                    totalPA += myPA; totalAway += away; totalHome += home;
                }
                report.AppendLine(string.Format("#{0} {1} games: PA {2}..{3} mean {4:F3}, runs {5:F3} : {6:F3}",
                    number, games, min, max, (double)totalPA/games, (double)totalAway/games, (double)totalHome/games));
            }
            report.AppendLine("Walkoff HR=" + walkOffHR + " other walkoffs=" + walkOffHit + " bottom skipped=" + hold +
                " ties=" + tied + " grand slams=" + grandSlam + " bases loaded walks=" + loadedWalk);
            report.AppendLine("Base masks 0..7 samples: " + string.Join(", ", coverage));
            report.AppendLine("PA results GroundOut..Strikeout: " +
                string.Join(", ", Array.ConvertAll(outcomes, x => x.ToString()), 3, 8));
            if (games >= 1000) Check(walkOffHR > 0 && walkOffHit > 0 && hold > 0 && tied > 0 &&
                loadedWalk > 0 && grandSlam > 0 && Array.IndexOf(coverage, 0) < 0, "coverage");
            for (int mode = 0; mode < 2; ++mode)
            {
                Result manual = mode == 0 ? Result.GroundOut : Result.HomeRun;
                int min = 99, max = 0;
                for (int seed = 0; seed < games; ++seed)
                {
                    var model = new Match(seed);
                    while (!model.Done)
                    {
                        if (model.Mine) model.Play(manual);
                        else model.Auto();
                        Check(model.PA > 1 || !model.Done, "one out ended game");
                    }
                    Check(model.PA >= 3 && model.PA == model.AB && model.Hits == model.PA * mode &&
                          model.HR == model.Hits && model.Runs == model.Hits, "fixed profile");
                    min = Math.Min(min, model.PA); max = Math.Max(max, model.PA);
                }
                report.AppendLine("#4 fixed " + manual + " over " + games + " games: PA " + min + ".." + max);
            }
            report.AppendLine("PASS");
            return report.ToString();
        }
    }
}
'@
Add-Type -TypeDefinition ($source + [Environment]::NewLine + $checks)
[KickAndBall.MatchChecks]::Run($Games)
