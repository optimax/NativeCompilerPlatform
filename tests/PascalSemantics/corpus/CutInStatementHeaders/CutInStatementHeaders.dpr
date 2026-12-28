program CutInStatementHeaders;

{ A name no scope declares and a dot after it in a statement's header, as dcc64 37.0 reads them (TO-DO-PAS "Native
  Pascal: E2029 and the Statements dcc64 Skips After a Name Reported Undeclared"): E2029 at the name after the dot for
  the word it wants after the header, then the statements after it skipped as it skips them. Written for these checks. }

var
  I: Integer;
  B: Boolean;
  O: TObject;

{ if: skipped up to a word that starts a statement, whose statement is the if's, an else after it the if's too. }
procedure IfToBegin;
begin
  Lost := 0;
  if Lost.Y then
    I := 'a';
  I := 'b';
  begin
    I := 'c';
  end
  else
    I := 'd';
  I := 'e';
end;

{ The first use of the name: E2029 left out, within 10 columns of its E2003 on the line. }
procedure IfFirstUse;
begin
  if Lost.Y then
    I := 'a';
  I := 'b';
  while False do
    I := 'c';
  I := 'd';
end;

{ while, with and for's last bound: skipped up to end too. }
procedure WhileToEnd;
begin
  Lost := 0;
  while Lost.Y do
    I := 'a';
  I := 'b';
end;

procedure WithToEnd;
begin
  Lost := 0;
  begin
    with O, Lost.Y do
      I := 'a';
    I := 'b';
  end;
  I := 'c';
end;

procedure ForToDo;
var
  L: Integer;
begin
  Lost := 0;
  for L := 1 to Lost.Y do
    L := 'a';
  I := 'b';
  repeat
    I := 'c';
  until True;
end;

{ for's first bound and case's selector: skipped up to to or of, the statement read on after it. }
procedure ForFrom;
var
  L: Integer;
begin
  Lost := 0;
  for L := Lost.Y + 1 downto 0 do
    L := 'a';
  I := 'b';
end;

procedure CaseOf;
begin
  Lost := 0;
  case Lost.Y(1) of
    1: I := 'a';
  end;
  I := 'b';
end;

{ The header up to the dot checked: E2012 for I + Lost, in E2029's place. }
procedure ConditionChecked;
begin
  Lost := 0;
  while I + Lost.Y > 0 do
    I := 'a';
  I := 'b';
end;

{ In parentheses in the header: "')' expected", then the header's skip. }
procedure InParentheses;
begin
  Lost := 0;
  while (Lost.Y) do
    I := 'a';
  I := 'b';
end;

type
  TThing = class
    procedure M;
  end;

procedure TThing.M;
begin
  Lost := 0;
  with Lost.Y do
    I := 'a';
  I := 'b';
end;

{ An if whose skip finds no word that starts a statement before its routine's end: it skips the next routine's heading
  and declarations, whose statements are then the routine's, and the main block's too. }
procedure IfIntoNext;
begin
  Lost := 0;
  if Lost.Y then
    I := 'a';
  I := 'b';
end;

procedure Next;
var
  K: Integer;
begin
  K := 'c';
end;

begin
  I := 'm';
end.
