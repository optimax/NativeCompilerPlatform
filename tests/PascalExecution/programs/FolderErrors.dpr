program FolderErrors;
{ ChDir, MkDir and RmDir under $I+ in a program that uses SysUtils (TO-DO-PAS "Native Pascal: System Routines npas
  Lacks"), as dcc64 37.0's program runs them: the error raised as EInOutError, its ErrorCode Windows' error and its
  message Delphi's of the code. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

var
  Base: string;

procedure Attempt(const What: string; Step: Integer);
begin
  try
    case Step of
      0: MkDir(Base);
      1: RmDir(Base);
      2: ChDir(Base);
      3: ChDir(Base + '\Sub');
      4: ChDir('');
      5: MkDir(PChar(Base + '\Sub'));
    end;
    WriteLn(What, ' done');
  except
    on E: EInOutError do
      WriteLn(What, ' ', E.ClassName, ' ', E.ErrorCode, ' ', E.Message);
  end;
end;

begin
  Base := ParamStr(0) + '.dir';
  Attempt('MkDir', 0);
  Attempt('MkDir again', 0);
  Attempt('RmDir', 1);
  Attempt('RmDir again', 1);
  Attempt('ChDir missing', 2);
  Attempt('ChDir missing path', 3);
  Attempt('ChDir empty', 4);
  Attempt('MkDir PChar missing path', 5);
  WriteLn('IOResult ', IOResult);
end.

(* Output:
MkDir done
MkDir again EInOutError 183 I/O error 183
RmDir done
RmDir again EInOutError 2 File not found
ChDir missing EInOutError 2 File not found
ChDir missing path EInOutError 3 Invalid filename
ChDir empty EInOutError 123 I/O error 123
MkDir PChar missing path EInOutError 3 Invalid filename
IOResult 0
*)
