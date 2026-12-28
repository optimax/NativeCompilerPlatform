program NamedShortStringNames;

{ A short string type declared with a name named so in E2010 and E2014 as dcc64 37.0 names it (TO-DO-PAS "Native Pascal:
  Named Short String and Real Types Named as dcc64"): TS20 = string[20] 'TS20', an alias of it too, a distinct type of
  it or of ShortString by its own name, an alias of ShortString 'ShortString', a string[N] of no name 'ShortString'; as
  a variable's, a parameter's, a function's result, a typed constant's, a field's, an element's of an array of it, a
  typecast's and through a pointer; a local type too. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TS20 = string[20];
  TS20B = TS20;
  TS20T = type TS20;
  TSS = ShortString;
  TSST = type ShortString;
  TS255 = string[255];
  TArr = array[0..1] of TS20;
  TDyn = array of TS20;
  PS20 = ^TS20;
  THold = record S: TS20; end;

const
  KS: TS20 = 'abc';

function GetS20: TS20; begin end;

procedure TakeRec(R: TRec); begin end;

procedure Local(P: TS20);
type
  TS5 = string[5];
var
  R: TRec;
  L: TS5;
begin
  R := P;
  R := L;
end;

var
  R: TRec;
  S20: TS20;
  S20B: TS20B;
  S20T: TS20T;
  SS: TSS;
  SST: TSST;
  S255: TS255;
  SA: string[20];
  A: TArr;
  D: TDyn;
  AA: array[0..1] of TS20;
  DD: array of TS20;
  P: PS20;
  H: THold;
begin
  R := S20;
  R := S20B;
  R := S20T;
  R := SS;
  R := SST;
  R := S255;
  R := SA;
  R := A;
  R := D;
  R := AA;
  R := DD;
  R := P^;
  R := GetS20;
  R := TS20(S20);
  R := TS20('abc');
  R := KS;
  R := H.S;
  R := AA[0];
  TakeRec(S20);
  TakeRec(S20T);
  R := S20[1];
  S20;
  S20T;
  SST;
  AA;
  DD;
end.
