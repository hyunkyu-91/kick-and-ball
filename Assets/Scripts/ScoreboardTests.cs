#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void TestBoards(){
        int auto=0,thirds=0,changes=0,scored=0,walkOff=0;
        for(int seed=0;seed<480;seed++){
            m=new Match(seed);
            for(int i=0;!m.Done&&i<300;i++){
                if(m.Mine){m.Play((i&1)==0?Result.Single:Result.Double);continue;}
                bool wasTop=m.Top;
                int inn=m.Inning,outs=m.Outs,prior=m.Runs,total=m.Away+m.Home;
                AdvanceBoard();auto++;
                bool side=wasTop!=m.Top;
                Check03(havePlay&&boardTop==wasTop&&boardInning==inn,"board changed too early");
                Check03(boardOuts==(side?3:m.Outs)&&boardOuts<=3&&(!changeEnds||outs==2),"out display drift");
                Check03((m.PlayerBase&m.Bases)==m.PlayerBase&&(!m.Top?m.PlayerBase==0:true),"ghost runner");
                Check03(m.Away+m.Home==total+AutoRuns&&scoredMe==(m.Runs>prior),"incorrect scoring banner");
                if(scoredMe){scored++;Check03(wasTop&&AutoRuns>0,"runner credited to wrong team");}
                if(changeEnds)thirds++;
                if(side){changes++;Check03(changeEnds&&boardOuts==3&&nextCall=="공수 교대","auto change before third out");}
                if(m.Done&&!boardTop&&AutoRuns>0&&autoResult>=Result.Single&&autoResult<Result.HomeRun){
                    int reached=(m.Bases&1)!=0?1:(m.Bases&2)!=0?2:3;
                    Check03((int)autoResult-(int)Result.Single+1==reached,"wrong walk-off credit");
                }
                if(m.Done&&!boardTop&&m.Home>m.Away&&AutoRuns>0)walkOff++;
            }
            Check03(m.Done,"unfinished");
        }
        Debug.Log($"KB03 BOARD games=480 completed={auto} thirdOut={thirds} change={changes} teammateScoresHodu={scored} walkoff={walkOff}");
        Check03(scored>0&&walkOff>0&&changes>0,"missing situations");
    }
    void BoardTest(){
        // These are just broadcast snapshots. The final-out tests exercise
        // AutoStep and real settlement independently with isolated pages.
        if(stage==0){
            muted=true;Go(Phase.Auto);TestBoards();stage=1;
        }
        autoTimer=90;
        if(age<.39f)return;
        if(stage>10){
            Check03(gameNo==0&&book.revision==0&&points==0,"saved test scores");
            Finish03();return;
        }
        if(age<.62f)return;
        int startSeed=stage==8?240:stage==9?3682:0;
        for(int seed=startSeed;seed<(stage==8||stage==9?startSeed+1:350);seed++){
            m=new Match(seed);last="";
            for(int i=0;!m.Done&&i<235;i++){
                if(m.Mine){m.Play(Result.Single);continue;}
                AdvanceBoard();
                bool hit=stage==1?boardTop&&m.LastOrder==1:
                    stage==2?changeEnds&&boardTop:
                    stage==3?!boardTop&&AutoRuns>0:
                    stage==4?m.PlayerBase>0&&AutoRuns==0:
                    stage==5?scoredMe:
                    stage==6?m.Done&&!boardTop&&m.Home>m.Away&&AutoRuns>0:
                    stage==7?changeEnds&&!boardTop&&boardInning==8:
                    stage==8?m.Done&&autoResult==Result.Single&&m.Bases==7&&swingLabel=="끝내기":
                    stage==9?m.Done&&autoResult==Result.Double&&m.Bases==6&&swingLabel=="끝내기":
                    changeEnds&&!boardTop&&m.Mine&&nextCall=="공수 교대";
                if(!hit)continue;
                age=0;autoTimer=90;playClock=clock-.21f;
                Debug.Log($"KB03 BOARD SNAP {stage} inning={boardInning} top={boardTop} score={m.Away}-{m.Home} outs={boardOuts} runs={AutoRuns} personal={scoredMe} base={m.PlayerBase} next={m.Inning} {m.Top} bases={m.Bases} result={autoResult} label={(AutoRuns>0?swingLabel:nextCall)}");
                Snap("board"+stage);stage++;return;
            }
        }
        Check03(false,"no board snapshot "+stage);Finish03();
    }
}
}
#endif
