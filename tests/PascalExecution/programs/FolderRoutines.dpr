program FolderRoutines;
{ ChDir, MkDir, RmDir and GetDir (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as dcc64 37.0's program runs
  them: under $I- Windows' error of each that fails in IOResult (183 a folder that is there, 2 one not found, 3 a path not
  found, 123 an empty name to ChDir), of a string and of a PChar; GetDir of drive 0 the current folder, of another drive
  the folder Windows keeps current on it, its root for a drive that is not there ('[' for 27, the drive cut to a Byte),
  in a string of any kind; under $I+ the error a runtime error that ends the program. }

{$APPTYPE CONSOLE}

var
  Base, Start, S: string;
  A: AnsiString;
  SS: ShortString;
  W: WideString;
  P: PChar;
  D: Integer;

procedure Show(const What: string);
var
  Code: Integer;
begin
  Code := IOResult;
  WriteLn(What, ' ', Code);
end;

begin
  Base := ParamStr(0) + '.dir';
  {$I-}
  GetDir(0, Start);
  MkDir(Base); Show('MkDir');
  MkDir(Base); Show('MkDir again');
  ChDir(Base); Show('ChDir');
  GetDir(0, S); WriteLn('GetDir in it ', S = Base);
  ChDir(Start); Show('ChDir back');
  GetDir(0, S); WriteLn('GetDir back ', S = Start);
  RmDir(Base); Show('RmDir');
  RmDir(Base); Show('RmDir again');
  ChDir(Base); Show('ChDir missing');
  ChDir(Base + '\Sub'); Show('ChDir missing path');
  MkDir(Base + '\Sub'); Show('MkDir missing path');
  RmDir(Base + '\Sub'); Show('RmDir missing path');
  ChDir(''); Show('ChDir empty');
  MkDir(''); Show('MkDir empty');
  RmDir(''); Show('RmDir empty');
  S := Base + '.pchar';
  P := PChar(S);
  MkDir(P); Show('MkDir PChar');
  ChDir(P); Show('ChDir PChar');
  ChDir(Start);
  RmDir(P); Show('RmDir PChar');
  GetDir(27, S); WriteLn('GetDir 27 ', S, ' ', Length(S));
  D := 256 + 27;
  GetDir(D, S); WriteLn('GetDir 283 ', S);
  D := 200;
  GetDir(D, S); WriteLn('GetDir 200 ', Ord(S[1]), ' ', Copy(S, 2, 2));
  GetDir(0, A); WriteLn('AnsiString ', A = AnsiString(Start));
  GetDir(0, SS); WriteLn('ShortString ', SS = ShortString(Start));
  GetDir(0, W); WriteLn('WideString ', W = Start);
  Show('IOResult');
  {$I+}
  MkDir(Base);
  RmDir(Base);
  WriteLn('checked');
  RmDir(Base);
  WriteLn('not reached');
end.

(* Output:
MkDir 0
MkDir again 183
ChDir 0
GetDir in it TRUE
ChDir back 0
GetDir back TRUE
RmDir 0
RmDir again 2
ChDir missing 2
ChDir missing path 3
MkDir missing path 3
RmDir missing path 3
ChDir empty 123
MkDir empty 3
RmDir empty 3
MkDir PChar 0
ChDir PChar 0
RmDir PChar 0
GetDir 27 [:\ 3
GetDir 283 [:\
GetDir 200 264 :\
AnsiString TRUE
ShortString TRUE
WideString TRUE
IOResult 0
checked
Runtime error   2 at 00007FF74405095D
*)
(* ExitCode: 2 *)
