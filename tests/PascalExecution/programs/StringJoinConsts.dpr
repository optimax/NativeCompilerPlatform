program StringJoinConsts;

{$APPTYPE CONSOLE}

// SysUtils' string.Join of an array of const beside its array of string, and which of two such
// overloads a bracketed list takes, as dcc64 37.0 (TO-DO-PAS "Native Pascal: string.Join of a
// Bracketed List Ambiguous as dcc64").

uses
  System.SysUtils, System.Variants;

type
  TThing = class
  end;

  TNamed = class
    function ToString: string; override;
  end;

function TNamed.ToString: string;
begin
  Result := 'named';
end;

var
  I: Integer;
  L: Int64;
  D: Double;
  E: Extended;
  Cu: Currency;
  B: Boolean;
  C: Char;
  AC: AnsiChar;
  S, T: string;
  AStr: AnsiString;
  SS: ShortString;
  P: PChar;
  PA: PAnsiChar;
  V: Variant;
  O: TObject;
  N: TNamed;
  Intf: IInterface;
  Ptr: Pointer;
  U: UInt64;
  Ca: Cardinal;
  Bt: Byte;
  Sg: Single;
  A: array of string;
  TA: TArray<string>;

procedure Take(const V: array of const); overload;
begin
  WriteLn('const ', Length(V));
end;

procedure Take(const V: array of string); overload;
begin
  WriteLn('string ', Length(V));
end;

begin
  I := -12; L := 5000000000; D := 1.25; E := 2.5; Cu := 3.75; B := True; C := 'c'; AC := 'a';
  S := 'str'; T := 'two'; AStr := 'ansi'; SS := 'short'; P := 'pchar'; PA := 'pansi';
  V := 42; Ptr := nil; U := 18446744073709551615; Ca := 4000000000; Bt := 200; Sg := 0.5;
  O := TObject.Create;
  N := TNamed.Create;
  // Each kind of item: its text, or '(Unknown) : ' and its VType
  WriteLn(string.Join(',', [I, 7, -3]));
  WriteLn(string.Join(',', [L, U, Ca, Bt]));
  WriteLn(string.Join(',', [D, E, Sg, 1.5]));
  WriteLn(string.Join(',', [Cu]));
  WriteLn(string.Join(',', [B, False]));
  WriteLn(string.Join(',', [C, 1]));
  WriteLn(string.Join(',', [AC]));
  WriteLn(string.Join(',', [S, 1]));
  WriteLn(string.Join(',', [AStr]));
  WriteLn(string.Join(',', [SS]));
  WriteLn(string.Join(',', [P, 1]));
  WriteLn(string.Join(',', [PA]));
  WriteLn(string.Join(',', [V]));
  WriteLn(string.Join(',', [O]));
  WriteLn(string.Join(',', [N, 1]));
  WriteLn(string.Join(',', [Ptr]));
  WriteLn(string.Join(',', [Intf]));
  WriteLn(string.Join(',', [TThing]));
  WriteLn(string.Join(',', [nil]));
  WriteLn(string.Join('', [1, 2, 3]));
  WriteLn(string.Join(' - ', [1]));
  WriteLn('[', string.Join(',', [S + '']), ']');
  WriteLn(string.Join(',', ['ab', 1]));
  WriteLn(string.Join(',', [1, 'ab', 2.5]));
  E := 1 / 3;
  WriteLn(string.Join(';', [E, 1e20, 0.1]));
  WriteLn(string.Join(',', [High(Int64), Low(Integer)]));
  // Join of an array of string
  WriteLn(string.Join(',', ['ab', 'cd']));
  WriteLn(string.Join(',', [S, T]));
  WriteLn(string.Join(',', [S]));
  WriteLn('[', string.Join(',', A), ']');
  TA := ['x', 'y'];
  WriteLn(string.Join('+', TA));
  WriteLn(string.Join(',', ['a', 'b', 'c'], 1, 2));
  // Which overload a list takes
  Take(['ab', 'cd']);
  Take([S, T]);
  Take([S]);
  Take([1, 2]);
  Take(['a', 1]);
  Take([I, S]);
  Take(A);
  Take(TA);
  Take([AStr]);
  Take([AStr, S]);
  Take(S);
  O.Free;
  N.Free;
end.

(* Output:
-12,7,-3
5000000000,-1,-294967296,200
1.25,2.5,0.5,1.5
3.75
True,False
(Unknown) : 9,1
a
str,1
(Unknown) : 11
(Unknown) : 4
(Unknown) : 10,1
pansi
(Unknown) : 13
TObject
named,1
(Unknown) : 5
(Unknown) : 14
TThing
(Unknown) : 5
123
1
[str]
ab,1
1,ab,2.5
0.333333333333333;1E20;0.1
9223372036854775807,-2147483648
ab,cd
str,two
str
[]
x+y
b,c
string 2
string 2
string 1
const 2
const 2
const 2
string 0
string 2
const 1
const 2
string 1
*)
