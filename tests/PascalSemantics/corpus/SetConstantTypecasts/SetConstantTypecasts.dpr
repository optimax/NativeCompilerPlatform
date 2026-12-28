program SetConstantTypecasts;

{ A typecast of a set constant, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: E2089 for a Set Typecast of a
  Bracketed List"): to a set type or to an ordinal, a bracketed list's (an empty one, a range's, one of a variable's
  element, one in parentheses), a set constant's name, and one that is itself such a typecast, E2089; another set's
  variable, a typed constant and a Byte's variable cast to a set type of their size are taken. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB, eC);
  TSet = set of 0..7;
  TOther = set of 0..7;
  TBig = set of Byte;
  TES = set of TE;
  TCS = set of AnsiChar;

const
  KSet = [1, 2];
  KTyped: TSet = [3];

var
  S: TSet;
  O: TOther;
  B: Byte;
  ES: TES;
  CS: TCS;
  Big: TBig;

begin
  S := TSet([1]);
  S := TSet([]);
  S := TSet([1..2]);
  S := TSet(KSet);
  S := TSet(O);
  S := TSet(B);
  S := TSet((([1])));
  Big := TBig([1, 200]);
  ES := TES([eA]);
  CS := TCS(['a']);
  S := TSet([1]) + [2];
  if 1 in TSet([1]) then WriteLn('in');
  S := TSet([B]);
  S := TSet(KTyped);
  S := TSet(TOther([1]));
  B := Byte(TSet([1]));
  B := Byte([1]);
  WriteLn(SizeOf(TSet([1])));
end.
