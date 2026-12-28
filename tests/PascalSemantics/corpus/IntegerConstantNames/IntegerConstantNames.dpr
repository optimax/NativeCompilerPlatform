program IntegerConstantNames;

{ An integer constant that is no typecast's named in E2010 and E2014 by its size as dcc64 37.0 names it (TO-DO-PAS "Native
  Pascal: Integer Constants Named as dcc64 Names Them"): 'Integer' for one of 4 bytes or fewer, a literal up to 4294967295,
  a constant declared as High of a type of 4 bytes or fewer or as such a literal, an operation of such operands, a
  Cardinal's ones too, a sign before one whose value an Integer or a Cardinal holds; 'Int64' for one of 8 bytes, a literal
  beyond 4294967295, High of an 8-byte type, an operation of an 8-byte operand, a signed one beside a Cardinal-sized one
  (W1024), a sign before one whose value no Integer or Cardinal holds. A typecast's, a constant declared as one, keeps its
  type's name. Given to a value, as an argument, as a case label and as a statement. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TSmall = 0..10;
  TBig = 0..5000000000;
  TColor = (Red, Green);

const
  KB = High(Byte);
  KW = 60000;
  K = High(Cardinal);
  KU = High(UInt64);
  KI64 = High(Int64);
  KN = -5;
  KBT = Byte(5);
  KWT = Word(7);
  KCT = Cardinal(9);
  KUT = UInt64(9);
  KIT = Int64(9);
  KSI = ShortInt(-1);
  KSM = TSmall(3);
  KS = High(TSmall);
  KBG = High(TBig);
  K5G = 5000000000;
  KNI = NativeInt(3);
  KNU = NativeUInt(3);
  KC2 = 4294967295;
  KK = KC2;

procedure TakeRec(R: TRec); begin end;
procedure TakeS(const S: string); begin end;

var
  S: string;
  R: TRec;
  C: TColor;
begin
  S := KB;
  S := KW;
  S := 4294967295;
  S := K;
  S := K + 0;
  S := -2147483648;
  S := Pred(4294967295);
  S := 3000000000 + 1;
  S := 18446744073709551615;
  S := KU;
  S := KI64;
  S := KN;
  S := KBT;
  S := KWT;
  S := KCT;
  S := KUT;
  S := KIT;
  S := KSI;
  S := KSM;
  S := KS;
  S := KBG;
  S := K5G;
  S := KNI;
  S := KNU;
  S := KK;
  S := 5;
  S := $FF;
  S := 5000000000;
  S := -5000000000;
  S := 9223372036854775807;
  S := 9223372036854775808;
  S := -4294967295;
  S := Byte(5);
  S := Cardinal(5);
  S := UInt64(5);
  S := KB + KB;
  S := KB shl 1;
  S := Succ(KB);
  S := -KB;
  S := Int64(5) + 0;
  S := Byte(5) + 0;
  S := KIT + 0;
  S := KUT + 0;
  S := High(Int64) - High(Int64);
  S := KI64 - KI64;
  S := KI64 div KI64;
  S := -KBT;
  S := -KCT;
  S := Pred(KU);
  S := KC2 div 2;
  S := not KC2;
  S := KC2 - KC2;
  S := KU div 2;
  S := -1 + KC2;
  R := KB;
  R := 4294967295;
  R := KU;
  TakeRec(KB);
  TakeRec(4294967295);
  TakeRec(KU);
  TakeS(KC2);
  TakeS(5000000000);
  case C of
    KC2: ;
  end;
  case C of
    KU: ;
  end;
  KB;
  4294967295;
  KU;
  KI64;
  K + 0;
end.
