program OpenCharArrayPointers;
{ An open array of characters taken as a pointer to its first character, as dcc64 37.0 takes it (TO-DO-PAS "Native
  Pascal: A + 1 of an Open Array of Char as a Pointer, as dcc64"): A + 1, I + A, A - 1 a PChar or a PAnsiChar read and
  written through, the distance of a pointer and the array either way round, the array compared with a pointer and nil
  by its address, assigned to a PChar and given to a PChar parameter, of a const, var and value parameter of Char,
  AnsiChar and WideChar given a static array, a bracketed list, a dynamic array, a slice and an empty dynamic array (nil),
  in a routine, a method and a unit's routine. The same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  OpenCharArrayPointersUnit;

type
  TObj = class
    function Second(const A: array of Char): Char;
  end;

var
  G: array[0..4] of Char = ('v', 'w', 'x', 'y', #0);
  GA: array[0..3] of AnsiChar = ('k', 'l', 'm', #0);
  DA: array of Char;

function FirstOf(P: PChar): Char;
begin
  Result := P^;
end;

procedure Show(const A: array of Char; const What: string);
var
  P, Q: PChar;
  N: NativeInt;
  I: Integer;
  B: Byte;
begin
  Write(What, ': ');
  if A = nil then
  begin
    WriteLn('nil ', Length(A), ' ', A - nil, ' ', A <> nil);
    Exit;
  end;
  P := A + 1;
  Write(P^, ' ');
  I := 2;
  P := A + I;
  Write(P^, ' ');
  B := 1;
  P := B + A;
  Write(P^, ' ');
  Q := A + 3;
  P := Q - 1;
  N := Q - A;
  Write(N, ' ', A - Q, ' ', P - A, ' ');
  Write(A = P, ' ', A < P, ' ', A + 2 = P, ' ', A <> nil, ' ', nil = A, ' ', P >= A, ' ');
  P := A - 0;
  Write(P^, ' ', (A + 1)^, ' ', PChar(A + 1)[1], ' ');
  P := A;
  Write(P^, ' ', FirstOf(A), ' ', FirstOf(A + 2), ' ', A - nil > 0);
  WriteLn;
end;

procedure ShowA(var A: array of AnsiChar);
var
  P: PAnsiChar;
  N: NativeInt;
begin
  P := A + 1;
  P^ := 'Z';
  N := P - A;
  WriteLn('ansi: ', A[1], ' ', N, ' ', (2 + A)^, ' ', A = P - 1, ' ', UnitThird(A));
end;

procedure ShowW(A: array of WideChar);
var
  P: PWideChar;
begin
  P := A + 1;
  P^ := 'Q';
  WriteLn('value: ', A[1], ' ', (A + 1)^, ' ', Ord((A + 2)^));
end;

function TObj.Second(const A: array of Char): Char;
var
  P: PChar;
begin
  P := A;
  Inc(P);
  if (P - A = 1) and (A + 1 = P) then Result := P^ else Result := '?';
end;

var
  L: array[1..3] of Char;
  O: TObj;
begin
  Show(G, 'global');
  L[1] := 'a';
  L[2] := 'b';
  L[3] := 'c';
  Show(L, 'local');
  Show(['p', 'q', 'r', 's'], 'list');
  SetLength(DA, 4);
  DA[0] := 'e';
  DA[1] := 'f';
  DA[2] := 'g';
  DA[3] := 'h';
  Show(DA, 'dynamic');
  Show(Slice(G, 4), 'slice');
  DA := nil;
  Show(DA, 'empty');
  ShowA(GA);
  WriteLn(GA[1]);
  ShowW(G);
  WriteLn(G[1]);
  O := TObj.Create;
  WriteLn('method: ', O.Second(G), ' ', O.Second(['s', 't']));
  O.Free;
end.

(* Output:
global: w x w 3 -3 2 FALSE TRUE TRUE TRUE FALSE TRUE v w x v v x TRUE
local: b c b 3 -3 2 FALSE TRUE TRUE TRUE FALSE TRUE a b c a a c TRUE
list: q r q 3 -3 2 FALSE TRUE TRUE TRUE FALSE TRUE p q r p p r TRUE
dynamic: f g f 3 -3 2 FALSE TRUE TRUE TRUE FALSE TRUE e f g e e g TRUE
slice: w x w 3 -3 2 FALSE TRUE TRUE TRUE FALSE TRUE v w x v v x TRUE
empty: nil 0 0 FALSE
ansi: Z 1 m TRUE m
Z
value: Q Q 120
w
method: w t
*)
