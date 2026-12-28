program OpenCharArraysMixed;
{ What section 16, item 6 of the Language Reference listed of open arrays of characters, as dcc64 37.0 takes them (TO-DO-PAS
  "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64"): an open array of Char
  compared with an open array of AnsiChar, the array of Char on the left always equal, the array of AnsiChar on the left
  its first four bytes against the array of Char's, unsigned and in order (each array here holding four bytes, or the two
  differing before one ends, as dcc64 reads past an array's end); an open array of AnsiChar, one from 0 and one from 1
  beside a Variant or an OleVariant in the comparisons and +, the variant as a short string, its text's first 255 bytes,
  beside the array's characters (an open one's and one from 0's up to the first #0), joined an AnsiString; Concat of an
  open array of characters and a string, a character, an integer, a Variant or another array, typed as + types it, the
  variant's text cut to 255 bytes there too, and an integer moving the array's PChar or PAnsiChar on. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants, OpenCharArraysMixedUnit;

procedure T(const S: ShortString); overload;
begin
  WriteLn('ShortString ', Length(S), ' [', S, ']');
end;

procedure T(const S: AnsiString); overload;
begin
  WriteLn('AnsiString ', Length(S), ' [', S, ']');
end;

procedure T(const S: UnicodeString); overload;
begin
  WriteLn('string ', Length(S), ' [', S, ']');
end;

procedure T(const S: WideString); overload;
begin
  WriteLn('WideString ', Length(S), ' [', S, ']');
end;

procedure T(const V: Variant); overload;
begin
  WriteLn('Variant [', V, ']');
end;

procedure T(P: PChar); overload;
begin
  WriteLn('PChar [', P, ']');
end;

procedure T(P: PAnsiChar); overload;
begin
  WriteLn('PAnsiChar [', P, ']');
end;

{ A long text's length and its ends. }
procedure L(const S: AnsiString);
begin
  WriteLn(Length(S), ' ', Copy(S, 1, 4), ' ', Copy(S, Length(S) - 3, 4));
end;

procedure Mixed(const A: array of Char; const AA: array of AnsiChar);
begin
  WriteLn('CA ', A = AA, ' ', A <> AA, ' ', A < AA, ' ', A > AA, ' ', A <= AA, ' ', A >= AA);
  WriteLn('AC ', AA = A, ' ', AA <> A, ' ', AA < A, ' ', AA > A, ' ', AA <= A, ' ', AA >= A);
end;

var
  Z: array[0..3] of AnsiChar;
  O: array[1..3] of AnsiChar;
  PA: PAnsiChar;

procedure Vars(const AA: array of AnsiChar; const V: Variant);
var
  OV: OleVariant;
begin
  WriteLn('AV ', AA = V, ' ', AA <> V, ' ', AA < V, ' ', AA > V, ' ', AA <= V, ' ', AA >= V);
  WriteLn('VA ', V = AA, ' ', V <> AA, ' ', V < AA, ' ', V > AA, ' ', V <= AA, ' ', V >= AA);
  WriteLn('join [', V + AA, '] [', AA + V, ']');
  WriteLn('ZV ', Z = V, ' ', V = Z, ' ', Z < V, ' ', V < Z, ' [', V + Z, '] [', Z + V, ']');
  WriteLn('OV ', O = V, ' ', V = O, ' ', O > V, ' ', V >= O, ' [', V + O, '] [', O + V, ']');
  OV := V;
  WriteLn('Ole ', AA = OV, ' ', OV = AA, ' [', OV + AA, '] [', AA + OV, ']');
  T(V + AA);
  T(Z + V);
end;

procedure Long(const AA: array of AnsiChar; const V: Variant);
begin
  L(V + AA);
  L(AA + V);
  L(V + Z);
  L(O + V);
  WriteLn(V = AA, ' ', AA < V, ' ', V > O);
  L(Concat(V, AA));
  L(Concat(AA, V));
  L(Concat(V, Z));
  L(Concat(Z, V));
  L(Concat(V, O));
  L(Concat(PA, V));
  L(Concat(V, PA));
  L(Concat(AA, V, AA));
end;

procedure Joins(const A: array of Char; const AA: array of AnsiChar);
var
  S: string;
  AnS: AnsiString;
  SS: ShortString;
  AC: AnsiChar;
  WS: WideString;
  U8: UTF8String;
  V: Variant;
begin
  S := 'st'; AnS := 'an'; SS := 'ss'; AC := 'd'; WS := 'ws'; U8 := 'u8'; V := 'vv';
  T(Concat(A, S));
  T(Concat(S, A));
  T(Concat(A, 'xy'));
  T(Concat('xy', A));
  T(Concat(A, WS));
  T(Concat(A, AnS));
  T(Concat(A, S, A));
  T(Concat(AA, 'x'));
  T(Concat('x', AA));
  T(Concat(AA, S));
  T(Concat(S, AA));
  T(Concat(AA, AnS));
  T(Concat(AnS, AA));
  T(Concat(AA, SS));
  T(Concat(SS, AA));
  T(Concat(AA, AC));
  T(Concat(AC, AA));
  T(Concat(AA, U8));
  T(Concat(AA, WS));
  T(Concat(AA, AA));
  T(Concat(AA, S, AA));
  T(Concat(AA, 'x', AA));
  T(Concat(AA, V));
  T(Concat(V, AA));
  T(Concat(AA, V, AA));
  T(Concat(V, AA, AA));
  T(Concat(V, AA, S));
  T(Concat(V, AA, SS));
  T(Concat(V, AA, AC));
  T(Concat(V, AA, V));
  T(Concat(AA, AA, V));
end;

procedure Moved(const A: array of Char; const AA: array of AnsiChar);
var
  NA: array[0..2] of AnsiChar;
  N1: array[1..2] of AnsiChar;
  WC: Char;
  I: Integer;
begin
  NA[0] := 'n'; NA[1] := 'a'; NA[2] := #0;
  N1[1] := 'o'; N1[2] := 'p';
  WC := 'w';
  I := 1;
  T(Concat(A, 2));
  T(Concat(2, A));
  T(Concat(AA, 2));
  T(Concat(2, AA));
  T(Concat(A, I));
  T(Concat(I, AA));
  T(Concat(AA, NA));
  T(Concat(NA, AA));
  T(Concat(AA, N1));
  T(Concat(N1, AA));
  T(Concat(AA, WC));
  T(Concat(WC, AA));
end;

var
  C3: array[0..2] of Char;
  A3: array[0..2] of AnsiChar;
  A6: array[0..5] of AnsiChar;
  V: Variant;
  Mixer: TMixer;
begin
  C3[0] := 'a'; C3[1] := 'b'; C3[2] := 'c';
  A3[0] := 'a'; A3[1] := 'b'; A3[2] := 'c';
  A6[0] := 'a'; A6[1] := #0; A6[2] := 'b'; A6[3] := #0; A6[4] := 'c'; A6[5] := #0;
  Mixed(C3, A3);
  Mixed(C3, A6);
  Mixed(['a', 'b'], ['a', #0, 'b', #0]);
  Mixed(['a', 'b'], ['a', #0, 'b', #1]);
  Mixed(['a', 'b'], ['a', #0, 'a', #9]);
  Mixed(['b', 'b'], ['a', #0, 'c', #0]);
  Mixed(['b'], ['a', #0]);
  Mixed(['a'], ['b', #0]);
  Mixed([#$4142, 'x'], ['B', 'A', 'x', #0]);
  Mixed([#$4142, 'x'], ['B', 'B', #0, #0]);
  Mixed([#$4142, 'x'], ['B', '@', 'z', 'z']);
  Mixed([#$00E9, 'a'], [#$E9, #0, 'a', #0]);
  Mixed(['a', 'a'], [#$E9, #0, 'a', #0]);
  Mixed(['a', 'b', 'c'], ['a', #0, 'b', #0, 'x']);
  Mixed(['a', 'b'], ['a', #0, 'b', #0, 'c', #0, 'd']);
  Mixed(['a', 'b', 'c', 'd'], ['a', #0, 'b', #0, 'q']);
  Z[0] := 'a'; Z[1] := 'b'; Z[2] := #0; Z[3] := 'z';
  O[1] := 'x'; O[2] := 'y'; O[3] := 'z';
  PA := 'pq';
  Vars(['a', 'b'], 'ab');
  Vars(['a', 'b', #0, 'c'], 'ab');
  Vars(['a', 'b'], 'abc');
  Vars(['b'], 'a');
  Vars([], '');
  Vars(['x', 'y', 'z'], 'xyz');
  Vars(['1', '2'], 12);
  Vars(['1', '2'], 3);
  Vars(['1', '.', '5'], 1.5);
  Vars(['T', 'r', 'u', 'e'], True);
  V := StringOfChar('v', 254) + 'wxyz';
  Long(['a', 'b'], V);
  Long(['a', 'b'], 'xyz');
  Joins(['a', 'b', #0, 'z'], ['p', 'q', #0, 'z']);
  Joins([], []);
  Moved(['a', 'b', 'c', 'd', #0], ['e', 'f', 'g', #0]);
  V := 'ab';
  WriteLn('main [', V + Z, '] [', O + V, '] ', Z = V, ' ', V < O, ' [', Concat(V, Z, O), ']');
  Mixer := TMixer.Create;
  Mixer.Tag := 't';
  WriteLn(Mixer.Join(['a', 'b'], 'ab'));
  WriteLn(Mixer.Join(['a', 'c'], 'ab'));
  WriteLn(Mixer.Join([], 7));
  WriteLn(Mixer.Order(['a', 'b'], ['a', #0, 'b', #0]), ' ', Mixer.Order(['a', 'b'], ['a', #1, 'b', #0]), ' ',
    Mixer.Order(['b', 'b'], ['a', #0, 'b', #0]));
  WriteLn(TMixer.Joined(['a'], ['b', 'c']));
  Mixer.Free;
end.
(* Output:
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE FALSE TRUE FALSE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE FALSE TRUE FALSE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE TRUE FALSE TRUE FALSE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE TRUE FALSE TRUE FALSE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE TRUE FALSE TRUE FALSE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE FALSE TRUE FALSE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE FALSE TRUE FALSE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE TRUE FALSE TRUE FALSE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC FALSE TRUE FALSE TRUE FALSE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
CA TRUE FALSE FALSE FALSE TRUE TRUE
AC TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [abab] [abab]
ZV TRUE TRUE FALSE FALSE [abab] [abab]
OV FALSE FALSE TRUE FALSE [abxyz] [xyzab]
Ole TRUE TRUE [abab] [abab]
AnsiString 4 [abab]
AnsiString 4 [abab]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [abab] [abab]
ZV TRUE TRUE FALSE FALSE [abab] [abab]
OV FALSE FALSE TRUE FALSE [abxyz] [xyzab]
Ole TRUE TRUE [abab] [abab]
AnsiString 4 [abab]
AnsiString 4 [abab]
AV FALSE TRUE TRUE FALSE TRUE FALSE
VA FALSE TRUE FALSE TRUE FALSE TRUE
join [abcab] [ababc]
ZV FALSE FALSE TRUE FALSE [abcab] [ababc]
OV FALSE FALSE TRUE FALSE [abcxyz] [xyzabc]
Ole FALSE FALSE [abcab] [ababc]
AnsiString 5 [abcab]
AnsiString 5 [ababc]
AV FALSE TRUE FALSE TRUE FALSE TRUE
VA FALSE TRUE TRUE FALSE TRUE FALSE
join [ab] [ba]
ZV FALSE FALSE FALSE TRUE [aab] [aba]
OV FALSE FALSE TRUE FALSE [axyz] [xyza]
Ole FALSE FALSE [ab] [ba]
AnsiString 2 [ab]
AnsiString 3 [aba]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [] []
ZV FALSE FALSE FALSE TRUE [ab] [ab]
OV FALSE FALSE TRUE FALSE [xyz] [xyz]
Ole TRUE TRUE [] []
AnsiString 0 []
AnsiString 2 [ab]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [xyzxyz] [xyzxyz]
ZV FALSE FALSE TRUE FALSE [xyzab] [abxyz]
OV TRUE TRUE FALSE TRUE [xyzxyz] [xyzxyz]
Ole TRUE TRUE [xyzxyz] [xyzxyz]
AnsiString 6 [xyzxyz]
AnsiString 5 [abxyz]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [1212] [1212]
ZV FALSE FALSE FALSE TRUE [12ab] [ab12]
OV FALSE FALSE TRUE FALSE [12xyz] [xyz12]
Ole TRUE TRUE [1212] [1212]
AnsiString 4 [1212]
AnsiString 4 [ab12]
AV FALSE TRUE TRUE FALSE TRUE FALSE
VA FALSE TRUE FALSE TRUE FALSE TRUE
join [312] [123]
ZV FALSE FALSE FALSE TRUE [3ab] [ab3]
OV FALSE FALSE TRUE FALSE [3xyz] [xyz3]
Ole FALSE FALSE [312] [123]
AnsiString 3 [312]
AnsiString 3 [ab3]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [1.51.5] [1.51.5]
ZV FALSE FALSE FALSE TRUE [1.5ab] [ab1.5]
OV FALSE FALSE TRUE FALSE [1.5xyz] [xyz1.5]
Ole TRUE TRUE [1.51.5] [1.51.5]
AnsiString 6 [1.51.5]
AnsiString 5 [ab1.5]
AV TRUE FALSE FALSE FALSE TRUE TRUE
VA TRUE FALSE FALSE FALSE TRUE TRUE
join [TrueTrue] [TrueTrue]
ZV FALSE FALSE FALSE TRUE [Trueab] [abTrue]
OV FALSE FALSE TRUE FALSE [Truexyz] [xyzTrue]
Ole TRUE TRUE [TrueTrue] [TrueTrue]
AnsiString 8 [TrueTrue]
AnsiString 6 [abTrue]
257 vvvv vwab
257 abvv vvvw
257 vvvv vwab
258 xyzv vvvw
FALSE TRUE FALSE
257 vvvv vwab
257 abvv vvvw
257 vvvv vwab
257 abvv vvvw
258 vvvv wxyz
257 pqvv vvvw
257 vvvv vwpq
259 abvv vwab
5 xyza yzab
5 abxy bxyz
5 xyza yzab
6 xyzx zxyz
FALSE TRUE FALSE
5 xyza yzab
5 abxy bxyz
5 xyza yzab
5 abxy bxyz
6 xyzx zxyz
5 pqxy qxyz
5 xyzp yzpq
7 abxy yzab
string 4 [abst]
string 4 [stab]
string 4 [abxy]
string 4 [xyab]
WideString 4 [abws]
AnsiString 4 [aban]
string 6 [abstab]
AnsiString 3 [pqx]
AnsiString 3 [xpq]
string 4 [pqst]
string 4 [stpq]
AnsiString 4 [pqan]
AnsiString 4 [anpq]
AnsiString 4 [pqss]
AnsiString 4 [sspq]
AnsiString 3 [pqd]
AnsiString 3 [dpq]
string 4 [pqu8]
WideString 4 [pqws]
AnsiString 4 [pqpq]
string 6 [pqstpq]
AnsiString 5 [pqxpq]
AnsiString 4 [pqvv]
AnsiString 4 [vvpq]
AnsiString 6 [pqvvpq]
AnsiString 6 [vvpqpq]
string 6 [vvpqst]
AnsiString 6 [vvpqss]
AnsiString 5 [vvpqd]
Variant [vvpqvv]
Variant [pqpqvv]
string 2 [st]
string 2 [st]
string 2 [xy]
string 2 [xy]
WideString 2 [ws]
AnsiString 2 [an]
string 2 [st]
AnsiString 1 [x]
AnsiString 1 [x]
string 2 [st]
string 2 [st]
AnsiString 2 [an]
AnsiString 2 [an]
AnsiString 2 [ss]
AnsiString 2 [ss]
AnsiString 1 [d]
AnsiString 1 [d]
string 2 [u8]
WideString 2 [ws]
AnsiString 0 []
string 2 [st]
AnsiString 1 [x]
AnsiString 2 [vv]
AnsiString 2 [vv]
AnsiString 2 [vv]
AnsiString 2 [vv]
string 4 [vvst]
AnsiString 4 [vvss]
AnsiString 3 [vvd]
Variant [vvvv]
Variant [vv]
PChar [cd]
PChar [cd]
PAnsiChar [g]
PAnsiChar [g]
PChar [bcd]
PAnsiChar [fg]
AnsiString 5 [efgna]
AnsiString 5 [naefg]
AnsiString 5 [efgop]
AnsiString 5 [opefg]
AnsiString 4 [efgw]
AnsiString 4 [wefg]
main [abab] [xyzab] TRUE TRUE [ababxyz]
tabababab=
tabacacab<
t77
0 1 -1
amnbcbckka
*)
