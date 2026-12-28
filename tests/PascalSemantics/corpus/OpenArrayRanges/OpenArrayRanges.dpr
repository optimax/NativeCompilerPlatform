program OpenArrayRanges;

{ A range in a bracketed list given to an open array or an array of const (TO-DO-PAS "Native Pascal: Ranges in an Open
  Array's Bracketed List"): dcc64 37.0's parser, which reads the list as the array's elements, reports E2029 "']' expected
  but '..' found" at the first range's '..', the range first or after other elements, of constants or of a variable, and
  reads on after it up to the routine's end, the rest of the call and the statements after it unread (no E2035 for the
  argument left, no E2003); the routines and declarations after it are bound. A set's parameter takes ranges. }

{$APPTYPE CONSOLE}

type
  TByteSet = set of Byte;

function Sum(const A: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I in A do Inc(Result, I);
end;

procedure Show(const A: array of const);
begin
end;

procedure Pair(const A: array of Integer; B: Integer);
begin
end;

procedure TakeSet(const S: TByteSet);
begin
end;

procedure First;
begin
  WriteLn(Sum([1..10]));
  WriteLn(Missing1);
end;

procedure AfterElements;
begin
  WriteLn(Sum([1, 2..3]));
end;

procedure OfConst;
begin
  Show([1..3]);
end;

procedure OfVariable;
var
  I: Integer;
begin
  I := 3;
  WriteLn(Sum([1..I]));
end;

procedure ArgumentLeft;
begin
  Pair([1..3], Missing2);
  Pair([1], Missing3);
end;

procedure SetTaken;
begin
  TakeSet([1..3]);
  WriteLn(Missing4);
end;

var
  V: Integer;
begin
  V := Missing5;
end.
