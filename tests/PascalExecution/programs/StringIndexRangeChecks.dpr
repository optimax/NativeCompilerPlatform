program StringIndexRangeChecks;
(* Indexes of each string type and of a dynamic array under {$R+} (TO-DO-PAS "Native Pascal: String and Dynamic Array Indexes
  Checked Only Under {$R+}, as dcc64"), read and written: a long string's, an AnsiString's, a UTF8String's and a WideString's
  outside 1..Length, an empty one's and a nil array's too, raise ERangeError (not EAccessViolation), a ShortString's and a
  string[5]'s outside 0..255 and 0..5, an array's outside 0..High. dcc64 37.0 prints the same. *)
{$APPTYPE CONSOLE}
{$R+}
uses
  SysUtils;
type
  TInts = array of Integer;
var
  S, E: string;
  A: AnsiString;
  U: UTF8String;
  W: WideString;
  SS: ShortString;
  S5: string[5];
  D, ND: TInts;
  I, J, K: Integer;
  C: Char;
  AC: AnsiChar;
procedure Report(const What: string; Step: Integer);
begin
  try
    case Step of
      0: I := Ord(S[J]);
      1: I := Ord(A[J]);
      2: I := Ord(U[J]);
      3: I := Ord(W[J]);
      4: I := Ord(SS[J]);
      5: I := Ord(S5[J]);
      6: I := D[J];
      7: I := Ord(E[J]);
      8: I := ND[J];
      9: S[J] := 'x';
      10: A[J] := 'x';
      11: D[J] := 9;
      12: SS[J] := 'x';
      13: S5[J] := 'x';
      14: E[J] := 'x';
      15: ND[J] := 1;
      16: W[J] := 'x';
    end;
    WriteLn(What, ' [', J, ']: no error');
  except
    on X: Exception do WriteLn(What, ' [', J, ']: ', X.ClassName);
  end;
end;
procedure Each(Index: Integer);
begin
  J := Index;
  Report('string read', 0);
  Report('AnsiString read', 1);
  Report('UTF8String read', 2);
  Report('WideString read', 3);
  Report('ShortString read', 4);
  Report('string[5] read', 5);
  Report('array read', 6);
  Report('empty string read', 7);
  Report('nil array read', 8);
end;
procedure EachWrite(Index: Integer);
begin
  J := Index;
  Report('string write', 9);
  Report('AnsiString write', 10);
  Report('array write', 11);
  Report('ShortString write', 12);
  Report('string[5] write', 13);
  Report('WideString write', 16);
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
  WriteLn('R+');
  Each(0);
  Each(4);
  Each(6);
  Each(-1);
  EachWrite(4);
  EachWrite(0);
  EachWrite(6);
  J := 1;
  Report('empty string write', 14);
  Report('nil array write', 15);
end.
(* Output:
R+
string read [0]: ERangeError
AnsiString read [0]: ERangeError
UTF8String read [0]: ERangeError
WideString read [0]: ERangeError
ShortString read [0]: no error
string[5] read [0]: no error
array read [0]: no error
empty string read [0]: ERangeError
nil array read [0]: ERangeError
string read [4]: ERangeError
AnsiString read [4]: ERangeError
UTF8String read [4]: ERangeError
WideString read [4]: ERangeError
ShortString read [4]: no error
string[5] read [4]: no error
array read [4]: ERangeError
empty string read [4]: ERangeError
nil array read [4]: ERangeError
string read [6]: ERangeError
AnsiString read [6]: ERangeError
UTF8String read [6]: ERangeError
WideString read [6]: ERangeError
ShortString read [6]: no error
string[5] read [6]: ERangeError
array read [6]: ERangeError
empty string read [6]: ERangeError
nil array read [6]: ERangeError
string read [-1]: ERangeError
AnsiString read [-1]: ERangeError
UTF8String read [-1]: ERangeError
WideString read [-1]: ERangeError
ShortString read [-1]: ERangeError
string[5] read [-1]: ERangeError
array read [-1]: ERangeError
empty string read [-1]: ERangeError
nil array read [-1]: ERangeError
string write [4]: ERangeError
AnsiString write [4]: ERangeError
array write [4]: ERangeError
ShortString write [4]: no error
string[5] write [4]: no error
WideString write [4]: ERangeError
string write [0]: ERangeError
AnsiString write [0]: ERangeError
array write [0]: no error
ShortString write [0]: no error
string[5] write [0]: no error
WideString write [0]: ERangeError
string write [6]: ERangeError
AnsiString write [6]: ERangeError
array write [6]: ERangeError
ShortString write [6]: no error
string[5] write [6]: ERangeError
WideString write [6]: ERangeError
empty string write [1]: ERangeError
nil array write [1]: ERangeError
*)
