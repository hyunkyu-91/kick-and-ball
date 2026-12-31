using System;
using UnityEngine;

namespace KickAndBall {
    // The same seed, test and position preference reconstruct the same board.
    // Display changes, previews and revisits never consume the match RNG.
    internal static class RookieClubs {
        internal const int Count = 8;
        readonly struct Club {
            internal readonly string region, nickname, animal, name;
            internal readonly Color main, accent;
            internal readonly int visitor;
            internal Club(string region, string nick, string animal, int main, int accent, int visitor) {
                this.region = region;
                nickname = nick;
                this.animal = animal;
                name = region + " " + nick;
                this.main = Rgb(main);
                this.accent = Rgb(accent);
                this.visitor = visitor;
            }
        }

        static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        static readonly Club[] teams = {
            new Club("서울","레오파즈","표범",  0x223045,0xFFD166,6),
            new Club("경기","울브스",  "늑대",  0x2257B5,0xDAE2EC,5),
            new Club("인천","크레인즈","두루미",0x143956,0x73E8C8,4),
            new Club("강원","베어스",  "곰",    0x12664B,0xFFF2CB,7),
            new Club("충청","이글스",  "독수리",0xD94C16,0x102641,2),
            new Club("전라","타이거스","호랑이",0xB61F37,0x081B32,1),
            new Club("경상","시걸스",  "갈매기",0x107CA8,0x092041,0),
            new Club("제주","스태그스","사슴",  0x6B4193,0xE7D5FF,3)
        };
        internal static string Region(int id) => teams[id].region;
        internal static string Name(int id) => teams[id].name;
        internal static string Short(int id) => teams[id].nickname;
        internal static string Animal(int id) => teams[id].animal;
        internal static Color Main(int id) => teams[id].main;
        internal static Color Accent(int id) => teams[id].accent;
        internal static int Opponent(int id) => teams[id].visitor;
        // A round robin with Jeju fixed. Day zero preserves the original four rivalries.
        internal static int Opponent(int id,int fixture) {
            int day = fixture % 7;
            if(day == 0) return Opponent(id);
            int pivot = (3 + day) % 7;
            if(id == 7) return pivot;
            return id == pivot ? 7 : (2 * pivot + 7 - id) % 7;
        }

        // Row 0 is a kicker. Row 1 is a pitcher. Each column has a signing
        // priority (column % 3) and a matching three-game incentive plan.
        static readonly string[,] needs = {
            {"장타자 영입","선두 타자 보강","득점권 해결사","중심 타선 보강","안타 생산력","하위 타선 보강","차세대 거포","연결 타자 영입"},
            {"강속구 투수","제구형 투수","변화구 보강","탈삼진 능력","볼넷 억제","위기 관리","결정구 보강","코너 공략"}
        };
        static readonly string[,] reasons = {
            {"한 방을 기대해요","정교한 킥이 필요해요","득점 기회를 살려요","담장을 노려 봐요","안타를 이어 주세요","타점을 맡기고 싶어요","큰 킥을 키워 봐요","빈틈을 노려 주세요"},
            {"구속을 더 키워요","낮게 제구해 주세요","변화로 승부해요","삼진을 기대해요","볼넷을 줄여 봐요","실점을 막아 주세요","빠른 공으로 끝내요","구석을 노려 봐요"}
        };
        internal static int Role(Match.Role duty, int slot) {
            if(duty == Match.Role.Kicker) {
                if(slot < 1 || slot > 9) throw new ArgumentOutOfRangeException(nameof(slot));
                return slot <= 2 ? 0 : slot <= 5 ? 1 : 2;
            }
            if(duty < Match.Role.Starter || duty > Match.Role.Closer)
                throw new ArgumentOutOfRangeException(nameof(duty));
            return (int)duty - (int)Match.Role.Starter;
        }

        internal static RookieOffer Offer(int club, bool arm, int score, int talent, int seed) {
            if((uint)club >= Count) throw new ArgumentOutOfRangeException(nameof(club));
            score = Math.Max(0, Math.Min(100, score));
            // A start and an odd stride permute all eight vacancies exactly once.
            // Every player sees all three priorities even on a very low test score.
            uint deck = unchecked((uint)seed * 2654435761u);
            int stride = 1 + 2 * (int)((deck >> 20) & 3u);
            int row = arm ? 1 : 0;
            int pick = ((int)(deck >> 29) + club * stride + row * 3) & 7;
            int focus = pick % 3;
            bool aligned = talent == focus;
            int urgency = (pick * 5 + 3) & 7;
            int fit = 30 + score * 35 / 100 + 2 * urgency + (aligned ? 19 : 0);

            // All figures in 만원. A strong fit moves money from variable to
            // guaranteed pay. The ceiling is independent of club and lineup.
            int ceiling = 4350 + 5 * score;
            int salary = 3000 + 2 * score + 20 * ((pick + row) % 4);
            int bonus = 520 - 10 * urgency - (aligned ? 80 : 0);
            return new RookieOffer(club, arm, fit, pick, needs[row,pick], reasons[row,pick],
                ceiling - salary - bonus, salary, bonus);
        }
    }

    internal readonly struct RookieOffer {
        internal readonly int club, fit, signing, salary, bonus;
        readonly int plan;
        internal int focus => plan % 3;
        internal readonly bool arm;
        internal readonly string need, reason;
        internal int total => signing + salary + bonus;
        internal RookieOffer(int club, bool arm, int fit, int plan, string need, string reason,
            int signing, int salary, int bonus) {
            this.club = club;
            this.arm = arm;
            this.fit = fit;
            this.plan = plan;
            this.need = need;
            this.reason = reason;
            this.signing = signing;
            this.salary = salary;
            this.bonus = bonus;
        }

        // The three clauses pay independently. A missed goal never cancels
        // a player’s other results. The final clause absorbs integer rounding.
        internal RookieGoal Goal(int role, int i) {
            if((uint)role > 2) throw new ArgumentOutOfRangeException(nameof(role));
            if((uint)i > 2) throw new ArgumentOutOfRangeException(nameof(i));
            int first = bonus / 5, second = bonus * (focus == 0 ? 3 : 4) / 10;
            int pay = i == 0 ? first : i == 1 ? second : bonus - first - second;
            RookieGoal Pick(RookieGoal a, RookieGoal b, RookieGoal c) => i == 0 ? a : i == 1 ? b : c;
            if(!arm) {
                bool lead = role == 0, middle = role == 1;
                var hits = new RookieGoal(RookieStat.Hits, lead ? 3 : 2, pay);
                var link = new RookieGoal(RookieStat.Hits, lead ? 5 : middle ? 4 : 3, pay);
                var streak = new RookieGoal(RookieStat.Hits, lead ? 6 : middle ? 5 : 4, pay);
                var rbi = new RookieGoal(RookieStat.Rbi, middle ? 2 : 1, pay);
                var drive = new RookieGoal(RookieStat.Rbi, middle ? 3 : 2, pay);
                var homer = new RookieGoal(RookieStat.Homers, middle ? 2 : 1, pay);
                switch(plan) {
                    case 0: return Pick(hits,drive,homer);
                    case 1: return Pick(hits,rbi,streak);
                    case 2: return Pick(hits,link,drive);
                    case 3: return Pick(hits,link,homer);
                    case 4: return Pick(hits,link,streak);
                    case 5: return Pick(hits,rbi,drive);
                    case 6: return Pick(hits,homer,streak);
                    default:return Pick(hits,link,rbi);
                }
            }
            // A starter gets two innings per fixture. Neither relief role
            // needs a lead or a save opportunity from the simulated teammates.
            bool starter = role == 0, closer = role == 2;
            var innings = new RookieGoal(RookieStat.Innings, starter ? 4 : 2, pay);
            var strike = new RookieGoal(RookieStat.Strikeouts, starter ? 2 : 1, pay);
            var punch = new RookieGoal(RookieStat.Strikeouts, starter ? 4 : closer ? 3 : 2, pay);
            var walks = new RookieGoal(RookieStat.Walks, starter ? 1 : 0, pay);
            var runs = new RookieGoal(RookieStat.Runs, starter ? 3 : closer ? 1 : 2, pay);
            var hold = new RookieGoal(RookieStat.Runs, runs.target + 1, pay);
            switch(plan) {
                case 0: return Pick(innings,strike,punch);
                case 1: return Pick(innings,walks,runs);
                case 2: return Pick(innings,strike,runs);
                case 3: return Pick(strike,hold,punch);
                case 4: return Pick(strike,walks,runs);
                case 5: return Pick(innings,hold,runs);
                case 6: return Pick(strike,walks,punch);
                default:return Pick(innings,hold,walks);
            }
        }

        internal int Earned(int role, RecordBook book) {
            int paid = 0;
            for(int i = 0; i < 3; ++i) {
                var condition = Goal(role,i);
                if(condition.Met(book)) paid += condition.pay;
            }
            return paid;
        }
        internal int Count(int role, RecordBook book) {
            int count = 0;
            for(int i = 0; i < 3; ++i)
                if(Goal(role,i).Met(book)) ++count;
            return count;
        }
    }

    internal enum RookieStat { Hits, Rbi, Homers, Innings, Strikeouts, Runs, Walks }
    internal readonly struct RookieGoal {
        internal readonly RookieStat stat;
        internal readonly int target, pay;
        internal RookieGoal(RookieStat stat, int target, int pay) {
            this.stat = stat;
            this.target = target;
            this.pay = pay;
        }
        internal bool limit => stat == RookieStat.Walks || stat == RookieStat.Runs;
        internal string label {
            get {
                switch(stat) {
                    case RookieStat.Hits: return target + "안타";
                    case RookieStat.Rbi: return target + "타점";
                    case RookieStat.Homers: return target + "홈런";
                    case RookieStat.Innings: return target + "이닝 소화";
                    case RookieStat.Strikeouts: return target + "탈삼진";
                    case RookieStat.Walks: return target == 0 ? "무볼넷" : "볼넷 " + target + "개 이하";
                    default: return target + "실점 이하";
                }
            }
        }
        int Games(RecordBook b) => b == null ? 0 : stat <= RookieStat.Homers ? b.games : b.pitchGames;
        int Value(RecordBook b) {
            if(b == null) return 0;
            switch(stat) {
                case RookieStat.Hits: return b.hits;
                case RookieStat.Rbi: return b.rbis;
                case RookieStat.Homers: return b.homers;
                case RookieStat.Innings: return b.outsPitched / 3;
                case RookieStat.Strikeouts: return b.strikeouts;
                case RookieStat.Walks: return b.walksIssued;
                default: return b.runsAllowed;
            }
        }
        // Input is the rookie's official three-game ledger only. The caller
        // freezes it at game three, before opening free play or other series.
        internal bool Met(RecordBook book) {
            int games = Games(book);
            if(games < 1 || games > 3 || target < 0 || pay <= 0) return false;
            if(limit) return games == 3 && book.outsPitched >= 9 && Value(book) <= target;
            return Value(book) >= target;
        }
        internal string Progress(RecordBook book) {
            int played = Games(book), value = Value(book);
            if(played > 3) return "시즌 종료";
            if(!limit) return value + " / " + target;
            string n = value + (stat == RookieStat.Walks ? "볼넷" : "실점");
            if(value > target) return n + " · 초과";
            return played == 3 ? n + " · 확정" : n + " · 진행";
        }
    }
}
