using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
    // One immutable score line per settled fixture. These are value types,
    // including the three slots in the card: a failed save cannot leak a draft.
    [Serializable] public struct SeriesLine {
        public string matchId;
        public int ours,theirs,turns,atBats,hits,homers,driven,outs,struck,allowed,conceded,pitches,top,uses;
        public int before,after,changed;
        public bool Signed=>Key(matchId);
        internal static bool Key(string id)=>!string.IsNullOrEmpty(id)&&id.Length==32&&Guid.TryParseExact(id,"N",out _);
        public int OnBase=>hits+turns-atBats;
        public int Result=>ours>theirs?1:ours<theirs?-1:0;
        public bool Valid(Match.Role job,int choice){
            if(!Signed||ours<0||theirs<0||ours>65536||theirs>65536||changed<0||changed>1||uses<0||uses>65536||
               choice==0&&uses>0||before<0||after<0||before>1400||after>1400||changed>uses)return false;
            if(changed==0&&(before!=0||after!=0))return false;
            if(job==Match.Role.Kicker)
                return turns>=1&&turns<65536&&atBats>=0&&atBats<=turns&&hits>=0&&hits<=atBats&&homers>=0&&homers<=hits&&
                    driven>=0&&driven<=4*turns&&driven<=ours&&outs==0&&struck==0&&allowed==0&&conceded==0&&pitches==0&&top>=0&&top<=1450&&
                    (changed==0||choice==1&&hits>0||choice==2&&homers>0&&after>=before);
            return turns==0&&atBats==0&&hits==0&&homers==0&&driven==0&&outs==(job==Match.Role.Starter?6:3)
                &&struck>=0&&struck<=outs&&allowed>=0&&allowed<=pitches&&conceded>=0&&conceded<=theirs&&
                pitches>=outs&&pitches<=65536&&top>=0&&top<=85&&uses<=pitches&&changed==0;
        }
        public static SeriesLine Capture(Match m,string tag,int maximum,int used,int prev,int next,bool decisive){
            return new SeriesLine{matchId=tag,ours=m.Ours,theirs=m.Theirs,turns=m.PA,atBats=m.AB,hits=m.Hits,homers=m.HR,driven=m.RBI,
                outs=m.Retired,struck=m.Ks,allowed=m.Allowed,conceded=m.Conceded,pitches=m.Pitches,top=maximum,uses=used,
                before=decisive?prev:0,after=decisive?next:0,changed=decisive?1:0};
        }
    }
    [Serializable] public struct SeriesCard {
        public string seriesId,edition;
        public int number,slot,played,choice;
        public Match.Role duty;
        public SeriesLine opener,second,finale;
        public bool Exists=>number>0;
        public bool Complete=>Exists&&played==3;
        public bool Pitching=>duty!=Match.Role.Kicker;
        public int Turns=>opener.turns+second.turns+finale.turns;
        public int Reached=>opener.OnBase+second.OnBase+finale.OnBase;
        public int Homers=>opener.homers+second.homers+finale.homers;
        public int Driven=>opener.driven+second.driven+finale.driven;
        public int OutCount=>opener.outs+second.outs+finale.outs;
        public int Runs=>opener.conceded+second.conceded+finale.conceded;
        public int Strikeouts=>opener.struck+second.struck+finale.struck;
        // Only the player's opportunities matter. No team score, win bonus or XP input.
        public bool Interest=>Complete&&(Pitching?OutCount>0&&6*Runs<=OutCount:Turns>0&&(Reached*5>=Turns*2||Homers>=2));
        public SeriesLine Line(int n)=>n==0?opener:n==1?second:finale;
        public static SeriesCard Start(int number,Match.Role role,int order){
            return new SeriesCard{seriesId=Guid.NewGuid().ToString("N"),edition=Guid.NewGuid().ToString("N"),number=number,duty=role,slot=order};
        }
        public bool Valid(int battingGames,int pitchingGames){
            if(!Exists)return number==0&&played==0&&string.IsNullOrEmpty(seriesId)&&string.IsNullOrEmpty(edition)&&choice==0&&slot==0&&
                duty==0&&Empty(opener)&&Empty(second)&&Empty(finale);
            if(number>999999||!SeriesLine.Key(seriesId)||!SeriesLine.Key(edition)||(uint)duty>3||slot<1||slot>9||(uint)played>3||
                (uint)choice>2||played<2&&choice!=0||played==3&&choice==0||played>(Pitching?pitchingGames:battingGames))return false;
            for(int i=0;i<3;i++){
                SeriesLine row=Line(i);
                if(i>=played){if(!Empty(row))return false;continue;}
                if(!row.Valid(duty,i==2?choice:0))return false;
                for(int j=0;j<i;j++)if(row.matchId==Line(j).matchId)return false;
            }
            return true;
        }
        static bool Empty(SeriesLine r)=>string.IsNullOrEmpty(r.matchId)&&r.ours==0&&r.theirs==0&&r.turns==0&&r.atBats==0&&
            r.hits==0&&r.homers==0&&r.driven==0&&r.outs==0&&r.struck==0&&r.allowed==0&&r.conceded==0&&r.pitches==0&&
            r.top==0&&r.uses==0&&r.before==0&&r.after==0&&r.changed==0;
        public bool Add(SeriesLine row){
            if(!Exists||Complete||played==2&&choice==0||!row.Valid(duty,played==2?choice:0))return false;
            for(int j=0;j<played;j++)if(Line(j).matchId==row.matchId)return false;
            if(played==0)opener=row;
            else if(played==1)second=row;
            else finale=row;
            played++;return true;
        }
        public string TeamRecord {
            get{
                int w=0,l=0;
                for(int i=0;i<played;i++){if(Line(i).Result>0)w++;else if(Line(i).Result<0)l++;}
                int d=played-w-l;
                return w+"승 "+(d>0?d+"무 ":"")+l+"패";
            }
        }
        public string Report=>Pitching?OutCount/3+"이닝   "+Strikeouts+"삼진   "+Runs+"실점":
            Turns+"타석   "+Reached+"출루   "+Homers+"홈런";
        // Display the same cut-offs used in Interest. Truncate to one decimal
        // so rounding cannot make an unsuccessful .399 appearance look like .400.
        public int RunLimit=>duty==Match.Role.Starter?3:1;
        public string ScoutGoal=>Pitching?(duty==Match.Role.Starter?"6이닝":"3이닝")+" 합계 "+RunLimit+"실점 이하":"출루율 40% 이상 또는 홈런 2개";
        public string ScoutLine {
            get{
                if(Pitching)return "개인 실점 "+Runs+"점   ·   관심 기준 "+RunLimit+"점 이하";
                int value=Turns>0?1000*Reached/Turns:0;
                string rate=value/10+(value%10==0?"":"."+(value%10));
                if(Homers>=2&&Reached*5>=Turns*2)return "출루율 "+rate+"%   ·   출루와 홈런 기준 모두 달성";
                if(Homers>=2)return "홈런 "+Homers+"개   ·   관심 기준 2개 이상";
                if(Reached*5>=Turns*2)return "출루율 "+rate+"%   ·   관심 기준 40% 이상";
                return "출루율 "+rate+"%   ·   관심 기준 40% 또는 홈런 2개";
            }
        }
        public string ScoutReason {
            get{
                if(Pitching){
                    if(Interest&&duty==Match.Role.Starter)
                        return Runs==0?"무실점 선발이라니, 또 보고 싶어요.":"긴 이닝을 잘 막았어요. 선발을 추천해요.";
                    if(Interest)return "위기 관리가 좋네요. 선발은 어때요?";
                    if(Strikeouts>=2)return duty==Match.Role.Closer?"삼진을 잘 잡네요. 다음엔 코스를 섞어 봐요.":"삼진 잡는 힘이 있네요. 마무리는 어때요?";
                    return duty==Match.Role.Middle?"다음엔 초구와 결정구의 속도를 바꿔 봐요.":"중계로 한 이닝에 집중해 보세요.";
                }
                if(Homers>0)return slot==4?"해결사다운 한 방이었어요. 4번을 추천해요.":"담장을 넘긴 힘, 4번에서 보여 줄래요?";
                if(Reached>0&&Reached*3>=Turns)return slot==1?"1번의 역할을 잘 해냈어요. 또 기대할게요.":"출루가 좋네요. 1번으로 기회를 열어 볼래요?";
                if(Driven>0)return "주자를 잘 불러들였어요. 5번은 어때요?";
                if(Reached>0)return "다음엔 수비가 비운 쪽으로 짧게 차 봐요.";
                return "6번에서 짧은 킥으로 첫 출루를 노려 봐요.";
            }
        }
    }
}
