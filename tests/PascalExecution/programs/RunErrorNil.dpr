program RunErrorNil;
{ A method called on nil in a program without SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors Without SysUtils as
  dcc64's"): no runtime error; the process ends at once with Windows' code for an access violation, and 'thing one',
  which Output holds, never written, as dcc64 37.0's program ends with its output redirected; the finally part runs
  first, as dcc64's does, what it writes lost with Output's buffer (TO-DO-PAS "Native Pascal: finally Parts Run Before
  a Crash Without SysUtils, and the Standard Files' InOutFunc and FlushFunc, as dcc64"; CrashFinallyNil). }
type
  TThing = class
  public
    Name: string;
    procedure Show; virtual;
  end;

procedure TThing.Show;
begin
  WriteLn('thing ', Name);
end;

var
  Thing: TThing;
begin
  Thing := TThing.Create;
  Thing.Name := 'one';
  Thing.Show;
  Thing.Free;
  Thing := nil;
  try
    Thing.Show;
  finally
    WriteLn('finally: lost with Output''s buffer');
  end;
end.
(* Output:
*)
(* ExitCode: -1073741819 *)
