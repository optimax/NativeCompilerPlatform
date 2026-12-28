program CrashFinallyNil;
{ A virtual method called on nil in a program without SysUtils (TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without
  SysUtils, and the Standard Files' InOutFunc and FlushFunc, as dcc64"): the finally parts around it run, an interface a
  local holds released with them, inner first, and no handler, neither on E: TObject nor a bare except nor else, before
  the process ends with Windows' code for an access violation, as dcc64 37.0's program runs them. What they write
  through Output is lost with Output's buffer, as dcc64's is, so they write to the standard output's handle at once. }

{$APPTYPE CONSOLE}

function GetStdHandle(Handle: Cardinal): THandle; stdcall; external 'kernel32.dll';
function WriteFile(Handle: THandle; const Buffer; Count: Cardinal; var Written: Cardinal; Overlapped: Pointer): LongBool;
  stdcall; external 'kernel32.dll';

type
  TThing = class(TInterfacedObject)
  public
    destructor Destroy; override;
  end;

  EMine = class
  end;

  TBox = class
  public
    procedure Show; virtual;
  end;

var
  Box: TBox;

procedure Say(const S: AnsiString);
var
  Line: AnsiString;
  Written: Cardinal;
begin
  Line := S + #13#10;
  WriteFile(GetStdHandle(Cardinal(-11)), PAnsiChar(Line)^, Length(Line), Written, nil);
end;

destructor TThing.Destroy;
begin
  Say('thing destroyed');
  inherited;
end;

procedure TBox.Show;
begin
  Say('not reached: shown');
end;

procedure Crash;
begin
  Box.Show;
end;

procedure Held;
var
  Thing: IInterface;
begin
  Thing := TThing.Create;
  Say('thing held');
  Crash;
  Say('not reached: after the crash');
end;

procedure Handled;
begin
  try
    try
      Held;
    except
      on E: EMine do
        Say('not reached: on EMine');
      on E: TObject do
        Say('not reached: on TObject');
    end;
  finally
    Say('finally around the handlers');
  end;
end;

procedure Otherwise;
begin
  try
    try
      Handled;
    except
      on E: EMine do
        Say('not reached: on EMine');
    else
      Say('not reached: else');
    end;
  finally
    Say('finally around else');
  end;
end;

begin
  Write('held in Output');
  try
    try
      try
        raise EMine.Create;
      except
        Say('a raised object handled');
      end;
      Otherwise;
    except
      Say('not reached: bare except');
    end;
  finally
    Say('outer finally');
  end;
  Say('not reached: the end');
end.
(* Output:
a raised object handled
thing held
thing destroyed
finally around the handlers
finally around else
outer finally
*)
(* ExitCode: -1073741819 *)
