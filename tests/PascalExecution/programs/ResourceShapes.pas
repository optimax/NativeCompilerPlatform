unit ResourceShapes;
{ The unit WindowsPointers.dpr uses (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and
  Lookups"): resource strings of a unit and a typed constant of their addresses, which its own code and a program's read
  through LoadResString, from its .nlib too. }

interface

resourcestring
  SYes = 'Yes';
  SNo = 'No';

const
  Answers: array[Boolean] of Pointer = (@SNo, @SYes);

function Answer(Value: Boolean): string;

implementation

function Answer(Value: Boolean): string;
begin
  Result := LoadResString(Answers[Value]);
end;

end.
