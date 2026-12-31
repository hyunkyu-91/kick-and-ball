# Compare only the two scorekeepers. No Unity profile or journal file is read.
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$source=Join-Path $root 'Checkpoints/KB20.1/KickAndBall-KB20.1-Source.zip'
$archive=[IO.Compression.ZipFile]::OpenRead($source)
try {
    $reader=[IO.StreamReader]::new($archive.GetEntry('KickAndBall_Rewind/Assets/Scripts/Match.cs').Open())
    try {$previous=$reader.ReadToEnd().Replace('namespace KickAndBall','namespace Before21')} finally {$reader.Dispose()}
} finally { $archive.Dispose() }
$next=[IO.File]::ReadAllText((Join-Path $root 'Assets/Scripts/Match.cs'))
$test=@'
public static class KB21Compare {
  public static string Run() {
    int turns=0,last=0,total=0;
    for(int id=0;id<4096;++id) {
      int role=id%4, seed=41+id*7411, seat=1+id%9;
      var a=role==0?new Before21.Match(seed,seat):Before21.Match.Pitching(seed,(Before21.Match.Role)role);
      var b=role==0?new KickAndBall.Match(seed,seat):KickAndBall.Match.Pitching(seed,(KickAndBall.Match.Role)role);
      a.StartJournal(); b.StartJournal();
      int t=0;
      while(!a.Done&&++t<400) {
        int input=(id+t*5+t/4)%9;
        int x=a.Mine?(int)a.Play((Before21.Result)input):(int)a.Auto();
        int y=b.Mine?(int)b.Play((KickAndBall.Result)input):(int)b.Auto();
        ++turns;
        if(x!=y||a.LastRuns!=b.LastRuns||a.LastRbi!=b.LastRbi||a.Bases!=b.Bases||a.PlayerBase!=b.PlayerBase
          ||a.Away!=b.Away||a.Home!=b.Home||a.Ours!=b.Ours||a.Inning!=b.Inning||a.Order!=b.Order
          ||a.Top!=b.Top||a.Outs!=b.Outs||a.Strikes!=b.Strikes||a.Balls!=b.Balls||a.Done!=b.Done||a.Mine!=b.Mine
          ||a.Runs!=b.Runs||a.RBI!=b.RBI||a.PA!=b.PA||a.HR!=b.HR||a.AB!=b.AB||a.Hits!=b.Hits
          ||a.Conceded!=b.Conceded||a.Faced!=b.Faced||a.Walked!=b.Walked||a.Allowed!=b.Allowed
          ||a.Ks!=b.Ks||a.CleanFrames!=b.CleanFrames||a.Pitches!=b.Pitches||a.PeakStreak!=b.PeakStreak
          ||a.Tape!=b.Tape)throw new System.Exception("state drift "+id+"/"+t);
      }
      if(!b.Done||KickAndBall.Match.Replay(seed,(KickAndBall.Match.Role)role,seat,a.Tape)==null)
        throw new System.Exception("journal drift "+id);
      for(int i=0;i<9;++i)if(a.AwayRuns[i]!=b.AwayRuns[i]||a.HomeRuns[i]!=b.HomeRuns[i])
        throw new System.Exception("linescore drift "+id);
      if(!b.LastTop&&b.Home>b.Away)++last;
      ++total;
    }
    return "KB21 LEGACY PASS games="+total+" turns="+turns+" walkoffs="+last+" roles=4 seats=9";
  }
}
'@
Add-Type -TypeDefinition ($previous+[Environment]::NewLine+$next.Replace('using System;','')+[Environment]::NewLine+$test)
[KB21Compare]::Run()
