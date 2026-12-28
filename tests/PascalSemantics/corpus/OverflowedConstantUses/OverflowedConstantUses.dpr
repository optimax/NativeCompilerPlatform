program OverflowedConstantUses;

{ An integer constant whose declaration overflowed (E2099) or divided by zero (E2098) is a constant later, as dcc64 37.0
  keeps it (TO-DO-PAS "Native Pascal: A Constant Whose Declaration Overflowed, Used Later"): of the operation's type, its
  value the result's low bits in that type (MaxInt + 1 -2147483648, High(Int64) + 1 Low(Int64), High(Cardinal) + 1 0,
  Word(65535) * Word(65535) -131071, a quotient's so, 0 of div and mod by 0), so that it is named 'Integer' or 'Int64'
  in E2010, warned of beyond a Byte (W1012), an array's bound below the other (E2011), a duplicate case label (E2030),
  and overflows again in another constant (K - 1, -K). Written for these checks. }

{$APPTYPE CONSOLE}

const
  K = MaxInt + 1;
  K64 = High(Int64) + 1;
  KC = High(Cardinal) + 1;
  KD = 1 div 0;
  KM = 1 mod 0;
  KS = Succ(High(Int64));
  KP = Pred(Low(Integer));
  K3 = (MaxInt + 1) + 5;
  K4 = K - 1;
  KQ = Low(Integer) div -1;
  KN = -K;
  KW = Word(65535) * Word(65535);
  KCM = Cardinal(0) - 1;
  K2 = K + 1;
  KT: Integer = K;

type
  TArr = array[0..K] of Byte;

var
  S: string;
  I: Integer;
  I64: Int64;
  B: Byte;
  D: Double;
  P: Pointer;
  C: Char;
  U: Cardinal;

begin
  S := K;
  I := K;
  B := K;
  D := K;
  P := K;
  C := K;
  S := K64;
  S := KC;
  S := KD;
  S := KM;
  S := KS;
  S := KP;
  S := K3;
  S := KQ;
  S := KN;
  S := KW;
  S := KCM;
  S := K2;
  WriteLn(K);
  if S = K then;
  I := K + 1;
  U := KCM;
  case I of
    K: ;
    -2147483648: ;
  end;
  case I64 of
    K64: ;
  end;
  case I of
    KC: ;
    0: ;
  end;
  case I of
    KD: ;
    0: ;
  end;
  case I of
    KM: ;
    0: ;
  end;
  case I of
    K3: ;
    -2147483643: ;
  end;
  case I of
    KW: ;
    -131071: ;
  end;
  S := MaxInt + 1;
  B := MaxInt + 1;
  I := (MaxInt + 1) div 2;
end.
