program ProgramRestBound;

{$APPTYPE CONSOLE}

{ A program's declarations and block after its block's end where its dot is missing are bound as dcc64 37.0 binds them
  (TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to the Program's
  End, as dcc64", its probes), each error on dcc64's line: the declarations the program's (a variable redeclared is
  E2004, a routine declared forward before the end implemented by them), the block bound after the main block (E2003);
  where that block's dot is missing too, W1011 after its end, the text after it ignored, so that a routine implemented
  there is E2065. }

var
  J: Integer;

procedure P; forward;
procedure Q; forward;
procedure S; forward;

procedure Show;
begin
  WriteLn(J);
end;

begin
  Show
end;

var
  J: Integer;

const
  C = 5;

type
  TT = Integer;

var
  V: TT;

procedure P;
begin
  WriteLn(J);
end;

procedure Q;
begin
  P;
end;

begin
  V := C;
  WriteLn(V);
  Q;
  WriteLn(Z);
end;

procedure S;
begin
end;

begin
end.
