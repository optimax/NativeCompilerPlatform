program SuccBeyondBounds;

{ Succ and Pred of a type's constant beyond its bounds (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them"), as dcc64 37.0 compiles
  them: an integer subrange's, warned of (W1012), and an enumeration's are kept as they are, in an assignment, a
  constant declared so, a typed constant and an argument, an enumeration's below its first value stored as its
  byte (255). }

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
  WriteLn('typed ', Ord(TK), ' ', Ord(TKC));
  Show('args', Succ(High(TSS)), Succ(Blue));
  WriteLn('ords ', Ord(K), ' ', Ord(KC), ' ', Ord(KP), ' ', Ord(KCP));
end.

(* Output:
assign 6 3
consts 6 3
pred -6 255
typed 6 3
args 6 3
ords 6 3 -6 -1
*)
