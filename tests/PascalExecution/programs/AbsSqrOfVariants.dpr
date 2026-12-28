program AbsSqrOfVariants;

// Abs and Sqr of a variant, as dcc64 37.0 computes them (TO-DO-PAS "Native Pascal: Abs and Sqr of a Variant as
// Variants"): an Extended of the variant's value as a Double, as Sqrt's is a Double of it (an integer's, a string's, a
// Boolean's, True -1, and a Currency's converted, Unassigned 0), an OleVariant's alike, Null and text no number
// EVariantTypeCastError naming Double; overloads take it as an Extended, a Variant parameter as a varDouble.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Which(X: Integer); overload; begin WriteLn('Integer ', X); end;
procedure Which(X: Int64); overload; begin WriteLn('Int64 ', X); end;
procedure Which(X: Double); overload; begin WriteLn('Double ', X:0:3); end;
procedure Which(X: Extended); overload; begin WriteLn('Extended ', X:0:3); end;
procedure Which(const X: Variant); overload; begin WriteLn('Variant ', VarTypeAsText(VarType(X)), ' ', VarToStr(X)); end;

procedure Only(X: Double); overload; begin WriteLn('Only Double ', X:0:3); end;
procedure Only(X: Integer); overload; begin WriteLn('Only Integer ', X); end;

procedure AsVariant(const X: Variant); begin WriteLn('AsVariant ', VarTypeAsText(VarType(X)), ' ', VarToStr(X)); end;

function Named(X: Single): string; overload; begin Result := 'Single'; end;
function Named(X: Double): string; overload; begin Result := 'Double'; end;
function Named(X: Extended): string; overload; begin Result := 'Extended'; end;
function Named(X: Int64): string; overload; begin Result := 'Int64'; end;
function Named(X: Variant): string; overload; begin Result := 'Variant'; end;

var
  V: Variant; O: OleVariant; C: Currency; D: Double; E: Extended; W: Variant;
begin
  V := -7; Which(Abs(V)); Which(Sqr(V));
  V := -2.5; Which(Abs(V)); Which(Sqr(V));
  V := '-3'; Which(Abs(V)); Which(Sqr(V));
  V := True; Which(Abs(V)); Which(Sqr(V));
  V := Unassigned; Which(Abs(V)); Which(Sqr(V));
  V := 5000000000; Which(Abs(V)); Which(Sqr(V));
  C := -1.25; V := C; Which(Abs(V)); Which(Sqr(V));
  V := Byte(200); Which(Abs(V)); Which(Sqr(V));
  O := -4; Which(Abs(O)); Which(Sqr(O));
  V := -3; Only(Abs(V)); AsVariant(Abs(V)); AsVariant(Sqr(V)); WriteLn(Abs(V) + 1);
  WriteLn(Named(Abs(V)), ' ', Named(Sqr(V)), ' ', Named(Sqrt(V)), ' ', Named(V));
  WriteLn(SizeOf(Abs(V)), ' ', SizeOf(Sqr(O)));
  V := -1.5; D := Abs(V); E := Sqr(V); W := Abs(V) * 2; WriteLn(D:0:2, ' ', E:0:2, ' ', VarTypeAsText(VarType(W)), ' ', VarToStr(W));
  try V := Null; Which(Abs(V)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  try V := Null; Which(Sqr(V)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  try V := 'abc'; Which(Abs(V)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  try O := Null; Which(Sqr(O)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  V := 1e200; Which(Sqr(V));
end.

(* Output:
Extended 7.000
Extended 49.000
Extended 2.500
Extended 6.250
Extended 3.000
Extended 9.000
Extended 1.000
Extended 1.000
Extended 0.000
Extended 0.000
Extended 5000000000.000
Extended 25000000000000000000.000
Extended 1.250
Extended 1.563
Extended 200.000
Extended 40000.000
Extended 4.000
Extended 16.000
Only Double 3.000
AsVariant Double 3
AsVariant Double 9
 4.00000000000000E+0000
Extended Extended Double Variant
8 8
1.50 2.25 Double 3
EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Extended +Inf
*)
