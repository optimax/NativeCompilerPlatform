program ConcatCharArrays;
{ Concat of character pointers and arrays of characters beside a Variant or an integer, as dcc64 37.0 types and joins
  them, as + joins its operands (TO-DO-PAS "Native Pascal: Concat of Character Pointers and Character Arrays Checked
  and Lowered as dcc64", its probes): a character pointer or an array of AnsiChar beside a Variant the AnsiString of
  both, the Variant's text after the pointer's characters; an array of characters from 0 beside an integer its PChar
  or PAnsiChar moved on; a join of those and a string a string. Each overload of Show writes its type. Written for
  these checks. }
{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TA0 = array[0..5] of Char;
  TB0 = array[0..5] of AnsiChar;
  TB1 = array[1..5] of AnsiChar;

procedure Show(P: PChar); overload; begin Writeln('PChar ', P); end;
procedure Show(P: PAnsiChar); overload; begin Writeln('PAnsiChar ', string(P)); end;
procedure Show(const S: string); overload; begin Writeln('string ', S); end;
procedure Show(const S: AnsiString); overload; begin Writeln('AnsiString ', string(S)); end;
procedure Show(const S: ShortString); overload; begin Writeln('ShortString ', string(S)); end;
procedure Show(const V: Variant); overload; begin Writeln('Variant ', VarToStr(V)); end;

var
  PC: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  A0: TA0;
  B0: TB0;
  B1: TB1;
  V, VS: Variant;
  I: Integer;
  S: string;

begin
  PC := 'Hello'; PA := 'World'; PW := 'Wide!'; A0 := 'abcde'; B0 := 'klmno'; B1 := 'pqrst'; V := 3; VS := 'var';
  I := 2; S := 'str';
  Show(Concat(PC, V));
  Show(Concat(PA, V));
  Show(Concat(PW, VS));
  Show(Concat(V, PC));
  Show(Concat(VS, PA));
  Show(Concat(B0, V));
  Show(Concat(V, B1));
  Show(Concat(A0, 2));
  Show(Concat(2, A0));
  Show(Concat(A0, I));
  Show(Concat(B0, I));
  Show(Concat(I, B0));
  Show(Concat(A0, 1, 1));
  Show(Concat(2, B0, 1));
  Show(Concat(A0, 2, 'x'));
  Show(Concat(PC, 2, V));
  Show(Concat(V, 2, PC));
  Show(Concat(PC, V, S));
  Show(Concat(B0, V, PC));
  Show(Concat(V, V, PW));
  Show(Concat(PC, VS, PC));
end.

(* Output:
AnsiString Hello3
AnsiString World3
AnsiString Wide!var
AnsiString 3Hello
AnsiString varWorld
AnsiString klmno3
AnsiString 3pqrst
PChar cde
PChar cde
PChar cde
PAnsiChar mno
PAnsiChar mno
PChar cde
PAnsiChar no
string cdex
AnsiString llo3
AnsiString 5Hello
string Hello3str
string klmno3Hello
AnsiString 6Wide!
string HellovarHello
*)
