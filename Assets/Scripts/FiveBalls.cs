using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
    // Store a whole round, never a synthetic best assembled from five attempts.
    // Ties use the sum of displayed decimetres. Fouls and whiffs are zero.
    public static class FiveBalls {
        public const int Size=5, Medal=3, Fence=900;
        public static bool Complete(int[] row)=>row!=null&&row.Length==Size;
        public static bool Valid(int attempts,int[] row){
            if(attempts==0)return row==null||row.Length==0;
            if(attempts<0||attempts>1000000||!Complete(row))return false;
            for(int i=0;i<Size;i++)if(row[i]<0||row[i]>1400)return false;
            return true;
        }
        public static int Homers(int[] row){
            int value=0;
            if(Complete(row))for(int i=0;i<Size;i++)if(row[i]>=Fence)value++;
            return value;
        }
        public static int Total(int[] row){
            int value=0;
            if(Complete(row))for(int i=0;i<Size;i++)value+=row[i];
            return value;
        }
        public static int Score(int[] row)=>Homers(row)*10000+Total(row);
        public static int Need(int[] best,int[] row,int before){
            int left=Max(0,Homers(best)-Homers(row));
            return left>Size-before?-1:left;
        }
    }
    public sealed partial class Game {
        bool derby,drivePlayed,driveWon,driveUnlock;
        readonly int[] driveShots=new int[FiveBalls.Size];
        int[] priorFive;
        int priorRounds;
        static readonly float[] driveLine={0,.63f,-.44f,.88f,-.82f};
        static readonly float[] driveTime={1.21f,1.32f,.99f,1.06f,.91f};
        static readonly float[] driveBreak={0,-82,-15,-109,64};
        static readonly string[] driveNames={"직구","커브","속구","큰 커브","고속 커브"};
        bool driveFinish=>derby&&trial>=FiveBalls.Size;
        bool driveCredited;
        int driveIndex=>Clamp(trial-(driveCredited?1:0),0,FiveBalls.Size-1);
        static string MetreText(int units)=>(units*.1f).ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
        void OpenDrive(){
            if(!MayBegin(false))return;
            ResetCourse();
            derby=false;drivePlayed=false;driveWon=driveUnlock=false;
            priorFive=book.driveBest;
            priorRounds=book.driveRounds;
            Go(Phase.DriveHub);FX(0);
        }
        void StartDrive(){
            if(!MayBegin(false))return;
            Begin(true);
            derby=true;drivePlayed=false;driveWon=driveUnlock=false;
            priorFive=book.driveBest;priorRounds=book.driveRounds;
            System.Array.Clear(driveShots,0,driveShots.Length);
            if(qa)Debug.Log($"KB05 FIVE start lv={Level} records={priorRounds} score={FiveBalls.Score(priorFive)}");
        }
        void DriveRoll(){
            int j=Clamp(trial,0,4);
            lane=driveLine[j];curve=driveBreak[j];rollTime=driveTime[j];
            wind=j==0?.78f:.65f;
            pitchTurn=1.21f/rollTime;pitchName=driveNames[j];
        }
        // The scoreboard, the pause menu and the save must agree from the
        // first landing frame. A miss without a flight settles at the call.
        void CreditDriveBall(){
            if(!derby||driveCredited||drivePlayed||trial>=FiveBalls.Size)return;
            driveCredited=true;
            trial++;
            if(kick.Homer)trialHR++;
            DriveCredit();
        }
        void DriveCredit(){
            if(!derby||drivePlayed||trial<1||trial>FiveBalls.Size)return;
            int value=kick.distance<=0?0:Clamp(Decimetres(kick.distance),0,1400);
            driveShots[trial-1]=value;
            if(!kick.Homer&&value>0&&!kick.placed)DriveAdvice();
            if(qa)Debug.Log($"KB05 FIVE shot={trial} lane={lane:F2} angle={kick.angle:F2} range={value} result={result} score={FiveBalls.Score(driveShots)}");
            if(!driveFinish)return;
            drivePlayed=true;
            driveWon=FiveBalls.Score(driveShots)>FiveBalls.Score(priorFive);
            driveUnlock=!book.Opener&&FiveBalls.Homers(driveShots)>=FiveBalls.Medal;
            if(driveWon||priorRounds==0)book.driveBest=(int[])driveShots.Clone();
            book.driveRounds=Min(1000000,book.driveRounds+1);
            pendingSave=!Save()&&store.Retryable;
            if(qa)Debug.Log($"KB05 FIVE complete prev={FiveBalls.Score(priorFive)} now={FiveBalls.Score(driveShots)} new={driveWon} earned={driveUnlock} attempts={book.driveRounds} revision={book.revision}");
        }
        void DriveNext(){
            if(!driveFinish){Ready();return;}
            derby=false;practice=false;RetrySave();
            Go(Phase.DriveHub);FX(driveWon?5:1);
        }
        bool HandleDriveMenu(Vector2 p,Vector2 origin){
            if(drivePlayed&&age<.34f)return true;
            bool In(float x,float y,float w,float h){
                var r=new Rect(x-w/2,y-h/2,w,h);
                return r.Contains(p)&&r.Contains(origin);
            }
            if(In(60,topPad+54,108,95)||In(270,Bottom-57,350,77)){BackToTitle();return true;}
            if(age>.25f&&In(270,Bottom-150,473,85)){StartDrive();return true;}
            return false;
        }
        string DriveTip(){
            if(trial>=FiveBalls.Size)return trialHR==5?"다섯 공 모두 홈런!":driveUnlock?"첫 타석 집중 킥 획득!":driveWon?"기록 경신!":"마지막 공까지 넘겼어요";
            int score=FiveBalls.Score(driveShots);
            if(trial==4&&priorRounds>0&&FiveBalls.Homers(priorFive)==trialHR+1){
                int target=FiveBalls.Total(priorFive)-FiveBalls.Total(driveShots)+1;
                if(target<=900)return "이번 공을 넘기면 기록 경신!";
                if(target<=Decimetres(93+19*Clamp01((Level-1)/9f)+extraPower))return MetreText(target)+" m 홈런으로 기록 도전";
            }
            if(trial==4&&trialHR==4)return "하나 더 넘기면 다섯 공 전부 홈런!";
            if(priorRounds>0&&score>FiveBalls.Score(priorFive))return "기록 돌파!   마지막까지 가보자";
            if(!book.Opener&&trialHR>=3)return "첫 타석 집중 킥까지 완주만 남았어요";
            if(!book.Opener&&trialHR<3&&trialHR+5-trial>=3)return "홈런 "+(3-trialHR)+"개 더 치면 첫 타석 집중 킥";
            return "공이 들어오는 쪽으로 길게 튕기세요";
        }
    }
}
