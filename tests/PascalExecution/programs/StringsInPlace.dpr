program StringsInPlace;
{ A string's characters written in place (TO-DO-PAS "Platform: A String's Characters Written in Place"): S[I] := C,
  SetLength, Delete and Insert write a string that is its own where it is, its address the same, and copy one that is
  shared or a literal first, the other strings that held it unchanged; a value parameter written leaves the caller's
  string, a var parameter is the caller's; Insert of a string into itself; UniqueString before a write through PChar;
  strings in a record's field, an array's element and a global; an index outside the string; a loop that writes many
  characters one by one. A call's result assigned in the main block is shared with the call's temporary until the block
  ends, as dcc64 keeps it (TO-DO-PAS "Native Pascal: String Reference Counts Where Section 16, Item 155 Lists Them, as
  dcc64"), so UniqueString makes it its own before its address is taken. }
uses
  SysUtils;

type
  TNamed = record
    Name: string;
  end;

var
  S, T, Literal: string;
  Named: TNamed;
  Names: array of string;
  Before: Pointer;
  P: PChar;
  I, Sum: Integer;

procedure WriteValue(S: string);
begin
  S[1] := 'v';
  Write(S, ' ');
end;

procedure WriteVar(var S: string);
begin
  S[1] := 'r';
end;

{ A local string, which the call borrows as Source: freed by the longer string, unless Insert holds it, a long one's
  memory given back to the system. }
procedure InsertItself;
var
  L: string;
begin
  L := StringOfChar('m', 300000);
  Insert(L, L, 1);
  WriteLn(Length(L), ' ', L[1], L[600000]);
end;

function Made(const Text: string): string;
begin
  Result := Copy(Text, 1, Length(Text));
end;

begin
  { Its own: written where it is. }
  S := Made('abcdef');
  UniqueString(S);
  Before := Pointer(S);
  S[2] := 'X';
  S[6] := 'Y';
  WriteLn(S, ' ', Pointer(S) = Before);

  { Shared: copied first, the other unchanged; then its own. }
  T := S;
  S[1] := 'Z';
  WriteLn(S, ' ', T, ' ', Pointer(S) = Before, ' ', Pointer(T) = Before);
  Before := Pointer(S);
  S[3] := 'W';
  WriteLn(S, ' ', Pointer(S) = Before);

  { A literal: copied, the literal unchanged. }
  S := 'literal';
  S[1] := 'L';
  Literal := 'literal';
  WriteLn(S, ' ', Literal);

  { The same character: the shared string made its own all the same, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal:
    What Section 16, Item 155 Still Lists of String Counts, as dcc64"). }
  T := S;
  S[1] := 'L';
  WriteLn(Pointer(S) = Pointer(T));

  { A value parameter written: the caller's string unchanged; a var parameter: the caller's. }
  S := Made('param');
  WriteValue(S);
  WriteLn(S);
  WriteVar(S);
  WriteLn(S);

  { SetLength: cut where it is, longer copied with #0 after, shared copied. }
  S := Made('123456789');
  UniqueString(S);
  Before := Pointer(S);
  SetLength(S, 4);
  WriteLn(S, ' ', Length(S), ' ', Pointer(S) = Before);
  SetLength(S, 6);
  WriteLn(Length(S), ' ', Ord(S[5]), ' ', Ord(S[6]), ' ', Copy(S, 1, 4));
  T := S;
  SetLength(S, 2);
  WriteLn(S, ' ', Length(T), ' ', Copy(T, 1, 4));
  SetLength(S, 0);
  WriteLn('[', S, '] ', Length(S));

  { Delete: in place where it is its own, shared copied, all of it ''. }
  S := Made('abcdefgh');
  UniqueString(S);
  Before := Pointer(S);
  Delete(S, 3, 2);
  WriteLn(S, ' ', Pointer(S) = Before);
  T := S;
  Delete(S, 1, 1);
  WriteLn(S, ' ', T);
  Delete(S, 2, 100);
  WriteLn(S);
  Delete(S, 1, 1);
  WriteLn('[', S, '] ', Length(S));
  S := Made('keep');
  Delete(S, 0, 1);
  Delete(S, 5, 1);
  Delete(S, 2, 0);
  WriteLn(S);

  { Insert: grown once; into a shared one; of a string into itself; at the ends. }
  S := Made('ace');
  Insert('b', S, 2);
  Insert('d', S, 4);
  WriteLn(S);
  T := S;
  Insert('>', S, 1);
  Insert('<', S, 100);
  WriteLn(S, ' ', T);
  S := Made('xy');
  Insert(S, S, 2);
  WriteLn(S);
  Insert('', S, 1);
  WriteLn(S);
  InsertItself;

  { UniqueString, then a write through PChar: another string that held it unchanged. }
  S := 'shared';
  T := S;
  UniqueString(S);
  P := PChar(S);
  P[0] := 'S';
  WriteLn(S, ' ', T);

  { A record's field, an array's element, a global. }
  Named.Name := Made('field');
  Named.Name[1] := 'F';
  SetLength(Names, 2);
  Names[0] := Made('element');
  Names[1] := Names[0];
  Names[1][1] := 'E';
  Delete(Names[0], 1, 1);
  WriteLn(Named.Name, ' ', Names[0], ' ', Names[1]);

  (* An index outside the string fails under $R+, the string unchanged (TO-DO-PAS "Native Pascal: String and Dynamic Array
    Indexes Checked Only Under {$R+}, as dcc64"). *)
  S := Made('abc');
{$R+}
  for I in [0, 4] do
    try
      S[I] := 'x';
    except
      on E: ERangeError do
        Write(I, ' ', E.ClassName, ' ');
    end;
{$R-}
  WriteLn(S);

  { Many characters written one by one. }
  SetLength(S, 200000);
  Before := Pointer(S);
  for I := 1 to Length(S) do
    S[I] := Char(Ord('a') + I mod 26);
  Sum := 0;
  for I := 1 to Length(S) do
    Inc(Sum, Ord(S[I]) - Ord('a'));
  WriteLn(Sum, ' ', S[1], S[26], ' ', Pointer(S) = Before);
end.

(* Output:
aXcdeY TRUE
ZXcdeY aXcdeY FALSE TRUE
ZXWdeY TRUE
Literal literal
FALSE
varam param
raram
1234 4 TRUE
6 0 0 1234
12 6 1234
[] 0
abefgh TRUE
befgh abefgh
b
[] 0
keep
abcde
>abcde< abcde
xxyy
xxyy
600000 mm
Shared shared
Field lement Element
0 ERangeError 4 ERangeError abc
2499936 ba TRUE
*)
