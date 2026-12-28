program RecordTextOperandErrors;
{ A record's value that its class operator Implicit converts to text beside what dcc64 37.0 joins and compares it with
  no string (TO-DO-PAS "Native Pascal: A Long String Joined With a Record That Converts to Text by Implicit, as dcc64"),
  its diagnostics on dcc64's lines: beside a Char constant, a short string, a character, a Variant, a PChar or another
  such record E2015, and so a record converting to a Char, a ShortString, an Integer or a Double beside a value of that
  type; beside a long string an operator other than + and the comparisons E2015, after the conversion's W1058 (A - R);
  beside a long string a record that converts to no text (S + RD, RD + S, A + RD, W < RD) E2010 naming the string, as
  before; and what dcc64 takes beside them: a string constant (R + 'xy', K + R) and a record converting to a short
  string beside a long string (S + RS, W1057). Written for these checks. }

type
  TR = record
    V: string;
    class operator Implicit(const A: TR): string;
  end;

  TRC = record
    V: Char;
    class operator Implicit(const A: TRC): Char;
  end;

  TRB = record
    V: Byte;
    class operator Implicit(const A: TRB): Integer;
  end;

  TRD = record
    V: Double;
    class operator Implicit(const A: TRD): Double;
  end;

  TRS = record
    V: ShortString;
    class operator Implicit(const A: TRS): ShortString;
  end;

class operator TR.Implicit(const A: TR): string;
begin
  Result := A.V;
end;

class operator TRC.Implicit(const A: TRC): Char;
begin
  Result := A.V;
end;

class operator TRB.Implicit(const A: TRB): Integer;
begin
  Result := A.V;
end;

class operator TRD.Implicit(const A: TRD): Double;
begin
  Result := A.V;
end;

class operator TRS.Implicit(const A: TRS): ShortString;
begin
  Result := A.V;
end;

const
  K = 'abc';

var
  S: string;
  A: AnsiString;
  W: WideString;
  SS: ShortString;
  S5: string[5];
  C: Char;
  AC: AnsiChar;
  I: Integer;
  X: Double;
  V: Variant;
  P: PChar;
  R, R2: TR;
  RC: TRC;
  RB: TRB;
  RD: TRD;
  RS: TRS;
  B: Boolean;
begin
  S := R + 'x';
  S := 'x' + R;
  S := R + 'xy';
  S := K + R;
  S := SS + R;
  S := R + SS;
  S := S5 + R;
  S := C + R;
  S := AC + R;
  S := C + RC;
  S := S + RS;
  I := I + RB;
  X := X + RD;
  S := V + R;
  S := R + V;
  S := R + R2;
  S := P + R;
  S := S + RD;
  S := RD + S;
  S := S - R;
  S := S * R;
  S := S / R;
  S := S mod R;
  B := S and R;
  B := S in R;
  S := S shl R;
  S := A - R;
  S := W * R;
  S := 'xy' - R;
  S := A + RD;
  S := W + RD;
  B := A = RD;
  B := W < RD;
  B := R = 'x';
  B := SS = R;
  B := S = RD;
  WriteLn(S, I, X, B);
end.
