unit CutInUnit;

{ A name no scope declares and a dot after it in a statement's header and in a call's arguments, in a unit's routines,
  methods and initialization, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: E2029 and the Statements dcc64 Skips
  After a Name Reported Undeclared"). Written for these checks. }

interface

type
  TThing = class
    procedure M;
    procedure N;
  end;

procedure P;

implementation

var
  I: Integer;

procedure One(A: Integer);
begin
end;

procedure P;
begin
  Lost := 0;
  while Lost.Y do
    I := 'a';
  I := 'b';
end;

procedure TThing.M;
begin
  Lost := 0;
  if Lost.Y then
    I := 'a';
  I := 'b';
  case I of
    1: I := 'c';
  end;
end;

procedure TThing.N;
begin
  Lost := 0;
  One(Lost.Y);
  I := 'a';
end;

initialization
  I := 'i';
  for I := Lost.Y to 2 do
    I := 'j';
  if Lost.Z then
    I := 'k';
  I := 'l';
  begin
    I := 'm';
  end;
end.
