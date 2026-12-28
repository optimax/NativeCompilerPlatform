program CharacterConstantsBeyondType;

{ Character constants beyond their type as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Character Constants Beyond
  Their Type as dcc64 Reports Them"). A WideChar constant above #$FF given to an AnsiChar is narrowed by Windows' ANSI code
  page, W1061 where the byte is another character (code page 1252 here: #$20AC and #$2019 are bytes of it): assigned, a
  typed constant's value, an argument, a typecast's, a case label (E2030 and E2011 of the byte), a set's element, Include's
  and a for loop's bound; a constant's name is taken silently. Compared with an AnsiChar it is E2015 where it loses
  information, and as an index of an array of AnsiChar E2010. A code beyond #$FFFF is a surrogate pair, a string of two
  characters (E2010 given to a character, E2008 to Ord); Chr of an integer beyond a Char's codes wraps silently. A Char
  subrange's label beyond it stays E1012 with W1018. }

{$APPTYPE CONSOLE}

const
  KC = #300;
  KE = #$20AC;
  KD = Succ(#300);
  KW = #70000;
  KA: AnsiChar = #300;
  KX: Char = #70000;
  KS = [#300];
  K1 = Chr(70000);

type
  TAL = 'a'..'z';
  TAS = set of AnsiChar;

var
  A: AnsiChar;
  C: Char;
  L: TAL;
  S: TAS;
  B: Boolean;
  I: Integer;
  W: string;
  Arr: array[AnsiChar] of Integer;
  AS1: AnsiString;
  P: PAnsiChar;

procedure TakeA(X: AnsiChar);
begin
end;

begin
  A := #300;
  A := #$20AC;
  A := #$100;
  A := #$3A9;
  A := #$2019;
  A := #$80;
  A := #$FFFF;
  A := #$D800;
  A := (#300);
  A := KC;
  A := (KC);
  A := KE;
  A := KD;
  A := Succ(#300);
  A := Succ(KC);
  A := Pred(KC);
  A := Chr(300);
  A := Chr(Ord(KC));
  A := Char(300);
  A := WideChar(#300);
  A := High(Char);
  A := Low(KC);
  A := Chr(70000);
  TakeA(#300);
  TakeA(#$20AC);
  TakeA(KC);
  TakeA(Succ(KC));
  A := AnsiChar(#300);
  A := AnsiChar(#$20AC);
  A := AnsiChar(KC);
  AS1[1] := #300;
  P^ := #300;
  for A := #300 to #$FF do;
  case A of
    #300: ;
  end;
  case A of
    #44: ;
    #300: ;
  end;
  case A of
    'I': ;
    #300: ;
  end;
  case A of
    'a'..#300: ;
  end;
  case A of
    KC: ;
  end;
  case A of
    #$20AC: ;
    #$80: ;
  end;
  case L of
    #300: ;
  end;
  S := [#$100];
  S := [#$100, 'a'];
  S := [#$20AC];
  S := [KC];
  S := ['A'..#$105];
  B := A in [#300];
  B := I in [#300];
  Include(S, #300);
  B := A = #$20AC;
  B := A = #$100;
  B := A = KC;
  B := A < #300;
  B := A = Succ(#300);
  B := A = KE;
  B := #300 = A;
  B := A <> #$FF;
  B := C = #300;
  Arr[#$20AC] := 1;
  Arr[KE] := 1;
  Arr[#$41] := 1;
  Arr[KC] := 1;
  Arr[Succ(#300)] := 1;
  C := #300;
  C := #70000;
  C := KW;
  C := #$10000;
  C := #$FFFF;
  A := #70000;
  A := 'a' + #300;
  I := Ord(#70000);
  I := Length(#70000);
  W := #70000;
  W := 'x' + #70000;
  W := #$D800#$DC00;
  W := #$10FFFF;
  C := Chr(-1);
  C := Chr(65536);
  C := K1;
end.
