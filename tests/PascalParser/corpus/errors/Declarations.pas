unit Corpus.Errors.Declarations;
{ Broken declarations (TO-DO-PAS "Aster: The Parser Corpus and Checks"). Written for these checks: each error gives one
  diagnostic, and the declarations after it parse as they would without it. }

interface

const
  First = 1
  Second = 2;

var
  Count: ;
  Name: string;

procedure Heading(A: Integer
procedure Next;

implementation

procedure Heading(A: Integer);
begin
end;

procedure Next;
  WriteLn('no begin');
end;

procedure AfterNext;
begin
end;

procedure MissingEnd;
begin
  WriteLn('no end');

procedure Last;
begin
end;

end.
