program StringLengthReadOtherwise;

{$APPTYPE CONSOLE}

{ string[N] where dcc64 37.0 reads no short string type (TO-DO-PAS "Native Pascal: string[N] in an Anonymous Method's
  Result, a Property's Index and a for-in Variable", its probes), each on dcc64's line: an anonymous method's result
  string[N] is string, its [N] an attribute dcc64 does not know (W1074), not bound (a name no scope declares is none), so
  that a reference to a function of a ShortString result does not take it (E2010 'Procedure'); for var M: string[3] in is
  E2032, its [3] in A read as a for loop's start value, the do and the statements after it skipped up to the block's end,
  "Expression expected" there, or up to a begin, whose block is the loop's statement. }

type
  TF = reference to function: string;
  TFS = reference to function: ShortString;

var
  F: TF;
  FS: TFS;
  A: array of string;
  X: Integer;

procedure Anonymous;
begin
  FS := function: string[5]
    begin
      Result := 'abc';
    end;
end;

procedure InRoutine;
var
  B: array of Integer;
begin
  for var N: string[10] in B do
    X := 1;
  X := 2;
end;

begin
  F := function: string[5]
    begin
      Result := 'abcdefgh';
    end;
  F := function: string[Missing]
    var
      Y: Integer;
    begin
      Y := 1;
      Result := 'x' + Chr(48 + Y);
    end;
  begin
    for var M: string[3] in A do
      WriteLn(M);
    WriteLn('skipped');
  end;
  begin
    for var M: string[3] in A do begin
      X := 'a';
    end;
    X := 'b';
  end;
  if X = 0 then
    for var M: string[3] in A do WriteLn(M);
  X := 'c';
end.
