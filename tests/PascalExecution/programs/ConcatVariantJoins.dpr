program ConcatVariantJoins;

// Concat of a Variant beside character pointers, arrays of AnsiChar, characters and strings, as dcc64 37.0 joins and
// types them (TO-DO-PAS "Native Pascal: UTF8String Joins, Concat of a Variant and AnsiChars Beside UTF-16 Strings,
// Checked After the Join Tasks", its probes): beside a character pointer or an array of AnsiChar an AnsiString of both,
// joined on with AnsiChars as bytes, an AnsiString (Concat(V, PA, PA)), with a string a string; beside anything else a
// Variant, the Variants' +. Each join's text and its type's name by its TypeInfo. dcc64 37.0 prints the same, built with
// {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.TypInfo, System.Variants;

type
  TAA = array[0..3] of AnsiChar; TA1 = array[1..3] of AnsiChar;
  TT = class
    class function N<T>(const X: T): string; static;
  end;

class function TT.N<T>(const X: T): string;
begin
  Result := string(PTypeInfo(TypeInfo(T))^.Name);
end;

var
  S: string; A: AnsiString; U: UTF8String; SS: ShortString; C: Char; AC: AnsiChar; AA: TAA; A1: TA1;
  PC: PChar; PA: PAnsiChar; V: Variant;

begin
  S := 's'; A := 'a'; U := 'u'; SS := 'ss'; C := 'c'; AC := 'd'; AA := 'aa'; A1 := 'a1x'; PC := 'pc'; PA := 'pa'; V := 'v';
  A := Concat(PA, V); WriteLn('Concat(PA, V) ', A, ' ', TT.N(Concat(PA, V)));
  A := Concat(V, PA); WriteLn('Concat(V, PA) ', A, ' ', TT.N(Concat(V, PA)));
  A := Concat(AA, V); WriteLn('Concat(AA, V) ', A, ' ', TT.N(Concat(AA, V)));
  A := Concat(V, A1); WriteLn('Concat(V, A1) ', A, ' ', TT.N(Concat(V, A1)));
  A := Concat(PC, V); WriteLn('Concat(PC, V) ', A, ' ', TT.N(Concat(PC, V)));
  A := Concat(V, PC); WriteLn('Concat(V, PC) ', A, ' ', TT.N(Concat(V, PC)));
  A := Concat(V, PA, PA); WriteLn('Concat(V, PA, PA) ', A, ' ', TT.N(Concat(V, PA, PA)));
  A := Concat(V, PA, AC); WriteLn('Concat(V, PA, AC) ', A, ' ', TT.N(Concat(V, PA, AC)));
  A := Concat(PA, V, AA); WriteLn('Concat(PA, V, AA) ', A, ' ', TT.N(Concat(PA, V, AA)));
  A := Concat(PA, V, SS); WriteLn('Concat(PA, V, SS) ', A, ' ', TT.N(Concat(PA, V, SS)));
  A := Concat(PA, V, A); WriteLn('Concat(PA, V, A) ', A, ' ', TT.N(Concat(PA, V, A)));
  S := Concat(PA, V, S); WriteLn('Concat(PA, V, S) ', S, ' ', TT.N(Concat(PA, V, S)));
  V := Concat(S, PA, V); WriteLn('Concat(S, PA, V) ', V, ' ', TT.N(Concat(S, PA, V)));
  V := Concat(AC, V); WriteLn('Concat(AC, V) ', V, ' ', TT.N(Concat(AC, V)));
  V := Concat(SS, V); WriteLn('Concat(SS, V) ', V, ' ', TT.N(Concat(SS, V)));
  V := Concat(U, V); WriteLn('Concat(U, V) ', V, ' ', TT.N(Concat(U, V)));
  V := Concat(C, V); WriteLn('Concat(C, V) ', V, ' ', TT.N(Concat(C, V)));
  V := Concat(V, 'x'); WriteLn('Concat(V, ''x'') ', V, ' ', TT.N(Concat(V, 'x')));
end.

(* Output:
Concat(PA, V) pav AnsiString
Concat(V, PA) vpa AnsiString
Concat(AA, V) aav AnsiString
Concat(V, A1) va1x AnsiString
Concat(PC, V) pcv AnsiString
Concat(V, PC) vpc AnsiString
Concat(V, PA, PA) vpapa AnsiString
Concat(V, PA, AC) vpad AnsiString
Concat(PA, V, AA) pavaa AnsiString
Concat(PA, V, SS) pavss AnsiString
Concat(PA, V, A) pavpavss AnsiString
Concat(PA, V, S) pavs string
Concat(S, PA, V) pavspav Variant
Concat(AC, V) dpavspav Variant
Concat(SS, V) ssdpavspav Variant
Concat(U, V) ussdpavspav Variant
Concat(C, V) cussdpavspav Variant
Concat(V, 'x') cussdpavspavx Variant
*)
