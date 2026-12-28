program StringIndexUnchecked;
(* Indexes of strings and dynamic arrays under {$R-} and {$R+} in one program (TO-DO-PAS "Native Pascal: String and Dynamic
  Array Indexes Checked Only Under {$R+}, as dcc64"): under {$R-} an index outside a string of each type, a dynamic array, a
  field's and a function's result raises nothing, as dcc64 37.0's reads past the end; a long string's and an AnsiString's
  #0 after the last character and the 0 before the first read, the #0 written there; an empty string's and a nil array's
  element read through nil, EAccessViolation; under {$R+} ERangeError outside 1..Length and 0..High, an empty and a nil
  one's too. Only values dcc64 37.0 and npas hold alike are written. dcc64 37.0 prints the same. *)
{$APPTYPE CONSOLE}
uses
  SysUtils;

type
  TInts = array of Integer;
  TRec = record
    A: TInts;
    S: string;
  end;

var
  S, E: string;
  A, EA: AnsiString;
  U: UTF8String;
  W: WideString;
  SS: ShortString;
  S5: string[5];
  D, ND: TInts;
  R: TRec;
  J, K: Integer;

function Make: TInts;
begin
  Result := [4, 5, 6];
end;

function MakeText: string;
begin
  Result := 'xyz';
end;

{$R-}
procedure Unchecked(const What: string; Step: Integer);
begin
  try
    case Step of
      0: K := Ord(S[J]);
      1: K := Ord(A[J]);
      2: K := Ord(U[J]);
      3: K := Ord(W[J]);
      4: K := Ord(SS[J]);
      5: K := Ord(S5[J]);
      6: K := D[J];
      7: K := Ord(E[J]);
      8: K := ND[J];
      9: K := Ord(EA[J]);
      10: K := R.A[J];
      11: K := Make[J];
      12: K := Ord(MakeText[J]);
      13: K := Ord(R.S[J]);
    end;
    WriteLn(What, ' [', J, ']: no error');
  except
    on X: Exception do WriteLn(What, ' [', J, ']: ', X.ClassName);
  end;
end;

procedure UncheckedValues;
begin
  J := 0;
  WriteLn('S[4] ', Ord(S[4]), ' S[0] ', Ord(S[J]), ' A[4] ', Ord(A[4]), ' A[0] ', Ord(A[J]), ' W[4] ', Ord(W[4]));
  S[4] := #0;
  A[4] := #0;
  WriteLn('written ', S, ' ', A, ' ', Length(S), ' ', Length(A));
  D[1] := 20;
  R.A[2] := 30;
  WriteLn('D ', D[0], ' ', D[1], ' ', D[2], ' R.A ', R.A[2], ' ', Length(R.A));
end;

{$R+}
procedure Checked(const What: string; Step: Integer);
begin
  try
    case Step of
      0: K := Ord(S[J]);
      1: K := Ord(A[J]);
      6: K := D[J];
      7: K := Ord(E[J]);
      8: K := ND[J];
      10: K := R.A[J];
      11: K := Make[J];
      12: K := Ord(MakeText[J]);
      14: S[J] := 'q';
      15: A[J] := 'q';
      16: D[J] := 7;
    end;
    WriteLn(What, ' [', J, ']: no error');
  except
    on X: Exception do WriteLn(What, ' [', J, ']: ', X.ClassName);
  end;
end;
{$R-}

procedure Each(Index: Integer);
begin
  J := Index;
  Unchecked('string', 0);
  Unchecked('AnsiString', 1);
  Unchecked('UTF8String', 2);
  Unchecked('WideString', 3);
  Unchecked('ShortString', 4);
  Unchecked('string[5]', 5);
  Unchecked('array', 6);
  Unchecked('field array', 10);
  Unchecked('function''s array', 11);
  Unchecked('function''s string', 12);
  Unchecked('field string', 13);
end;

procedure EachChecked(Index: Integer);
begin
  J := Index;
  Checked('checked string', 0);
  Checked('checked AnsiString', 1);
  Checked('checked array', 6);
  Checked('checked field array', 10);
  Checked('checked function''s array', 11);
  Checked('checked function''s string', 12);
  Checked('checked string write', 14);
  Checked('checked AnsiString write', 15);
  Checked('checked array write', 16);
end;

begin
  S := 'abc';
  UniqueString(S);
  A := 'abc';
  U := 'abc';
  W := 'abc';
  SS := 'abc';
  S5 := 'abc';
  D := [1, 2, 3];
  R.A := [7, 8, 9];
  R.S := 'def';
  WriteLn('R-');
  Each(3);
  Each(4);
  Each(0);
  J := 1;
  Unchecked('empty string', 7);
  Unchecked('nil array', 8);
  Unchecked('empty AnsiString', 9);
  UncheckedValues;
  WriteLn('R+');
  EachChecked(3);
  EachChecked(4);
  EachChecked(0);
  J := 1;
  Checked('checked empty string', 7);
  Checked('checked nil array', 8);
  WriteLn(S, ' ', A, ' ', D[0], ' ', D[1], ' ', D[2]);
end.
(* Output:
R-
string [3]: no error
AnsiString [3]: no error
UTF8String [3]: no error
WideString [3]: no error
ShortString [3]: no error
string[5] [3]: no error
array [3]: no error
field array [3]: no error
function's array [3]: no error
function's string [3]: no error
field string [3]: no error
string [4]: no error
AnsiString [4]: no error
UTF8String [4]: no error
WideString [4]: no error
ShortString [4]: no error
string[5] [4]: no error
array [4]: no error
field array [4]: no error
function's array [4]: no error
function's string [4]: no error
field string [4]: no error
string [0]: no error
AnsiString [0]: no error
UTF8String [0]: no error
WideString [0]: no error
ShortString [0]: no error
string[5] [0]: no error
array [0]: no error
field array [0]: no error
function's array [0]: no error
function's string [0]: no error
field string [0]: no error
empty string [1]: EAccessViolation
nil array [1]: EAccessViolation
empty AnsiString [1]: EAccessViolation
S[4] 0 S[0] 0 A[4] 0 A[0] 0 W[4] 0
written abc abc 3 3
D 1 20 3 R.A 30 3
R+
checked string [3]: no error
checked AnsiString [3]: no error
checked array [3]: ERangeError
checked field array [3]: ERangeError
checked function's array [3]: ERangeError
checked function's string [3]: no error
checked string write [3]: no error
checked AnsiString write [3]: no error
checked array write [3]: ERangeError
checked string [4]: ERangeError
checked AnsiString [4]: ERangeError
checked array [4]: ERangeError
checked field array [4]: ERangeError
checked function's array [4]: ERangeError
checked function's string [4]: ERangeError
checked string write [4]: ERangeError
checked AnsiString write [4]: ERangeError
checked array write [4]: ERangeError
checked string [0]: ERangeError
checked AnsiString [0]: ERangeError
checked array [0]: no error
checked field array [0]: no error
checked function's array [0]: no error
checked function's string [0]: ERangeError
checked string write [0]: ERangeError
checked AnsiString write [0]: ERangeError
checked array write [0]: no error
checked empty string [1]: ERangeError
checked nil array [1]: ERangeError
abq abq 7 20 3
*)
