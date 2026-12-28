program CutCallsAndMembers;

{ A call or a member after a name no scope declares and a dot, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Call
  or a Member After a Name Reported Undeclared"): E2066 at the name after the dot, and the statement from that name on
  bound as it is, its errors more than 10 columns after E2066 reported. Written for these checks. }

type
  TR = record
    F: Integer;
  end;

  TThing = class
    procedure M;
  end;

var
  I: Integer;
  O: TR;

procedure Pair(A, Z: Integer);
begin
end;

function Rec: TR;
begin
end;

procedure Calls;
begin
  Lost := 1;
  Lost.Pair(1,              'x');
  Lost.Pair(1);
  I := Lost.Pair(1,         'x');
  Lost.Pair(Gone         ,  'x');
  Lost.Pair(1, 2)        .F;
  Lost.Pair(1, 2).Z      := 3;
  I := Lost.Pair(1, 2)        .F;
end;

procedure Members;
begin
  Lost := 1;
  Lost.O.F               := 'x';
  Lost.O                 .G;
  I := Lost.O.F          + 'x';
  Lost.O.F               ;
  Lost.Rec               .F       := 'x';
  Lost.Gone              .F       := 3;
end;

{ A procedure's call before a member's name, without a cut. }
procedure ProcedureMember;
begin
  Pair(1, 2)             .F;
  Pair(1, 2).F           := 3;
end;

procedure TThing.M;
begin
  Lost := 1;
  Lost.O.F               := 'x';
  Lost.Pair(1,              'x');
end;

begin
  Lost := 1;
  Lost.O.F               := 'x';
  Lost.Pair(1,              'x');
end.
