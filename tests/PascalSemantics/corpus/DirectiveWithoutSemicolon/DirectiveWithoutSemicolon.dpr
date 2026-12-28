program DirectiveWithoutSemicolon;
{ A directive right after a routine's heading, its semicolon left out, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
  A forward Routine's E2067 and the Declarations dcc64 Reads as Its Body"): a calling convention and overload taken;
  inline and a hint E1030; virtual, forward and the others that change how a routine is bound E2070, skipped and not
  applied, so that a method stays static and a forward routine's declarations after it are its body, the program's
  block among them, its dot then "';' expected" and the end of file "Declaration expected". }
{$APPTYPE CONSOLE}

type
  TC = class
    procedure M virtual;
    procedure N;
  end;

procedure TC.M;
begin
end;

procedure TC.N;
begin
end;

procedure Fast stdcall;
begin
end;

procedure Twice overload;
begin
end;

procedure Inlined inline;
begin
end;

procedure Later(X: Integer) forward;

var
  I: Integer;

procedure Inner;
begin
  I := 1;
end;

begin
  Inner;
  WriteLn(I);
end.
