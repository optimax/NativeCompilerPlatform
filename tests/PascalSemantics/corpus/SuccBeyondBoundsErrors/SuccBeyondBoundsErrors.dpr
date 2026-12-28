program SuccBeyondBoundsErrors;

{ Succ and Pred of a type's constant beyond its bounds (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them"), as dcc64 37.0 reports
  them: W1012 where an integer subrange's is given to the subrange (assigned, a typed constant's value, an
  argument), nothing for an enumeration's or at a constant's declaration, E1012 for an enumeration subrange's. }

{$APPTYPE CONSOLE}

type
  TSS = -5..5;
  TColor = (Red, Green, Blue);
  TColorSub = Green..Blue;

const
  K = Succ(High(TSS));
  KP = Pred(Low(TSS));
  KC = Succ(High(TColor));
  KCP = Pred(Low(TColor));
  KS = Succ(High(TColorSub));
  TK: TSS = Succ(High(TSS));
  TKC: TColor = Succ(Blue);

procedure Show(const Name: string; S: TSS; C: TColor);
begin
  WriteLn(Name, ' ', Ord(S), ' ', Ord(C));
end;

var
  B: TSS;
  C: TColor;
  CS: TColorSub;

begin
  B := Succ(High(TSS));
  C := Succ(Blue);
  WriteLn('assign ', Ord(B), ' ', Ord(C));
  B := K;
  C := KC;
  WriteLn('consts ', Ord(B), ' ', Ord(C));
  B := KP;
  C := KCP;
  WriteLn('pred ', Ord(B), ' ', Ord(C));
  CS := KS;
  WriteLn('sub ', Ord(CS));
  WriteLn('typed ', Ord(TK), ' ', Ord(TKC));
  Show('args', Succ(High(TSS)), Succ(Blue));
  WriteLn('ords ', Ord(K), ' ', Ord(KC), ' ', Ord(KP), ' ', Ord(KCP));
end.
