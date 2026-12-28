program ClosedInstanceConstants;
{ A true constant of SizeOf of a type parameter that each instance of a generic type gives, named through a closed instance
  outside the generic body (TBox<Integer>.RC, BI.RS), a constant of that instance as dcc64 37.0 takes it: in a true
  constant and its operations, a typed constant, an array's bound, a set's bound and a case label, of an Int64 where it is
  named alone; an integer div or mod by 0 in such a constant 0, in the generic body too, and / by 0 an infinity or NaN;
  SizeOf of a type of its own name made of a type parameter in the body (PT = ^T) no constant, an Int64 (TO-DO-PAS "Native
  Pascal: A Generic Body's SizeOf(T) Constant in a Typed Constant and Through a Closed Instance, as dcc64"). Its output is
  dcc64's. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Variants;

type
  TRec = record
    A, B, C: Int64;
  end;

  TBox<T> = record
    V: T;
    const RC = SizeOf(T) * 10;
    const RS = SizeOf(T);
    const RH = Chr(SizeOf(T) + 64);
    const RD = 10 div (SizeOf(T) - SizeOf(T));
    const RM = 7 mod (SizeOf(T) - 4);
    const RF = SizeOf(T) / (SizeOf(T) - SizeOf(T));
    procedure Divs;
    procedure Sized;
  end;

  TCls<T> = class
    const CK = SizeOf(T) + 100;
  end;

  TPair<A, B> = record
    const PS = SizeOf(A) + SizeOf(B);
  end;

procedure Show(X: Integer); overload;
begin
  WriteLn('  Show(Integer) ', X);
end;

procedure Show(X: Int64); overload;
begin
  WriteLn('  Show(Int64) ', X);
end;

procedure TBox<T>.Divs;
const
  K = SizeOf(T);
  Z = K - K;
  D = 10 div Z;
  M = 10 mod Z;
  R = K / Z;
  F = 10 div (K - 4);
  G = -7 div Z;
  H = 3.5 / Z;
  I = Z / Z;
begin
  WriteLn('D ', D, ' M ', M, ' F ', F, ' G ', G);
  WriteLn('R ', R:0:2, ' H ', H:0:2, ' I ', I:0:2);
  WriteLn('RD ', RD, ' RM ', RM, ' RF ', RF:0:2);
end;

procedure TBox<T>.Sized;
type
  PT = ^T;
var
  H: Variant;
begin
  Show(SizeOf(PT));
  H := SizeOf(PT);
  WriteLn(VarTypeAsText(VarType(H)));
end;

const
  K1 = TBox<Integer>.RC;
  K2 = TBox<Integer>.RC * 2;
  K3 = TBox<Integer>.RS + 1;
  KB = TBox<Byte>.RC;
  KR = TBox<TRec>.RS;
  KH = TBox<Byte>.RH;
  KD = TBox<Integer>.RD;
  KC = TCls<Byte>.CK;
  KP = TPair<Byte, Int64>.PS;
  TC: Integer = TBox<Integer>.RC;
  TA: array[0..1] of Integer = (TBox<Byte>.RC, TBox<Integer>.RS);

var
  BI: TBox<Integer>;
  BB: TBox<Byte>;
  BR: TBox<TRec>;
  A: array[0..TBox<Integer>.RS - 1] of Byte;
  AB: array[0..BI.RS] of Byte;
  S: set of 0..TBox<Integer>.RC;
  H: Variant;
  N: Integer;
begin
  try
    WriteLn('-- constants');
    WriteLn(K1, ' ', K2, ' ', K3, ' ', KB, ' ', KR, ' ', KH, ' ', KD, ' ', KC, ' ', KP);
    WriteLn(TC, ' ', TA[0], ' ', TA[1]);
    WriteLn(Length(A), ' ', Length(AB), ' ', SizeOf(S));
    WriteLn(TBox<Integer>.RF:0:2, ' ', TBox<Byte>.RM, ' ', TBox<Integer>.RM, ' ', TBox<string>.RC, ' ', BR.RC);
    WriteLn('-- types');
    Show(K1);
    Show(K2);
    Show(K3);
    Show(TBox<Integer>.RC);
    Show(BI.RS);
    Show(TBox<Integer>.RS + 1);
    Show(KC);
    H := K1;
    WriteLn(VarTypeAsText(VarType(H)));
    H := TBox<Integer>.RC;
    WriteLn(VarTypeAsText(VarType(H)));
    H := K3;
    WriteLn(VarTypeAsText(VarType(H)));
    WriteLn(SizeOf(K1), ' ', SizeOf(K3), ' ', SizeOf(TBox<Integer>.RS));
    WriteLn('-- labels');
    for N := 0 to 50 do
      case N of
        TBox<Integer>.RC: WriteLn('case RC ', N);
        TBox<Byte>.RS: WriteLn('case RS ', N);
        BB.RC + 1: WriteLn('case BB.RC + 1 ', N);
      end;
    WriteLn('-- bodies');
    BI.Divs;
    BB.Divs;
    BI.Sized;
    BB.Sized;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- constants
40 80 5 10 24 A 0 101 9
40 10 4
4 5 8
+Inf 1 0 80 240
-- types
  Show(Int64) 40
  Show(Integer) 80
  Show(Integer) 5
  Show(Int64) 40
  Show(Int64) 4
  Show(Integer) 5
  Show(Int64) 101
Int64
Int64
Int64
8 8 8
-- labels
case RS 1
case BB.RC + 1 11
case RC 40
-- bodies
D 0 M 0 F 0 G 0
R +Inf H +Inf I Nan
RD 0 RM 0 RF +Inf
D 0 M 0 F -3 G 0
R +Inf H +Inf I Nan
RD 0 RM 1 RF +Inf
  Show(Int64) 8
Int64
  Show(Int64) 8
Int64
*)
