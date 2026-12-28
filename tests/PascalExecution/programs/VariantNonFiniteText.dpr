program VariantNonFiniteText;
{ A variant's text INF or NAN (TO-DO-PAS "Native Pascal: A Variant of INF or NAN Given to a Double"), as dcc64 37.0 reads
  it: INF after spaces and a sign, or NAN after spaces, in any case, with nothing after it, is the infinity or the NaN
  given to a real (a Double, a Single, an Extended, a TDateTime), in VarAsType to a real, beside a real or an integer in
  +, -, *, / and comparisons, a Currency product's Double too, and in Sqrt, Round, Trunc and Str; True as a Boolean,
  and 1 as an integer; no Currency ('INF ', '-NAN' and 'Infinity' no number at all). A NaN beside a number compares
  equal, and is the least Currency, as dcc64's; a real beyond a Currency's range EVariantOverflowError. }
uses
  System.SysUtils, System.Variants, System.Math;

var
  V, W: Variant;
  D: Double;
  S: Single;
  E: Extended;
  C: Currency;
  I: Integer;
  L: Int64;
  U: UInt64;
  Q: Cardinal;
  B: Byte;
  T: TDateTime;
  Truth: Boolean;
  Texts: array of string;
  Reals: array of Double;
  K: Integer;

procedure Try1(const Name: string; P: TProc);
begin
  try
    P;
  except
    on X: Exception do
      WriteLn(Name, ' ', X.ClassName, ': ', X.Message);
  end;
end;

begin
  Texts := ['INF', '-INF', 'NAN', 'inf', '+INF', 'NaN', '-NAN', ' INF', '  nan', 'INF ', 'Infinity', '1e400'];
  for K := 0 to High(Texts) do
  begin
    V := Texts[K];
    Try1('[' + Texts[K] + '] D', procedure begin D := V; WriteLn('[', Texts[K], '] D ', D); end);
    Try1('[' + Texts[K] + '] S', procedure begin S := V; WriteLn('[', Texts[K], '] S ', S); end);
    Try1('[' + Texts[K] + '] E', procedure begin E := V; WriteLn('[', Texts[K], '] E ', E); end);
    Try1('[' + Texts[K] + '] T', procedure begin T := V; WriteLn('[', Texts[K], '] T ', T); end);
    Try1('[' + Texts[K] + '] C', procedure begin C := V; WriteLn('[', Texts[K], '] C ', C); end);
    Try1('[' + Texts[K] + '] I', procedure begin I := V; WriteLn('[', Texts[K], '] I ', I); end);
    Try1('[' + Texts[K] + '] L', procedure begin L := V; WriteLn('[', Texts[K], '] L ', L); end);
    Try1('[' + Texts[K] + '] U', procedure begin U := V; WriteLn('[', Texts[K], '] U ', U); end);
    Try1('[' + Texts[K] + '] Q', procedure begin Q := V; WriteLn('[', Texts[K], '] Q ', Q); end);
    Try1('[' + Texts[K] + '] B', procedure begin B := V; WriteLn('[', Texts[K], '] B ', B); end);
    Try1('[' + Texts[K] + '] Boolean', procedure begin Truth := V; WriteLn('[', Texts[K], '] Boolean ', Truth); end);
    Try1('[' + Texts[K] + '] + 1', procedure begin W := V + 1; WriteLn('[', Texts[K], '] + 1 ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] * 1.5', procedure begin W := V * 1.5; WriteLn('[', Texts[K], '] * 1.5 ', VarType(W), ' ', VarToStr(W)); end);
    W := 2.5e10;
    Try1('[' + Texts[K] + '] * D', procedure begin W := V * W; WriteLn('[', Texts[K], '] * D ', VarType(W), ' ', VarToStr(W)); end);
    W := 2;
    Try1('[' + Texts[K] + '] / 2', procedure begin W := V / W; WriteLn('[', Texts[K], '] / 2 ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] div 2', procedure begin W := V div W; WriteLn('[', Texts[K], '] div 2 ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] AsDouble', procedure begin W := VarAsType(V, varDouble); WriteLn('[', Texts[K], '] AsDouble ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] AsSingle', procedure begin W := VarAsType(V, varSingle); WriteLn('[', Texts[K], '] AsSingle ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] AsCurrency', procedure begin W := VarAsType(V, varCurrency); WriteLn('[', Texts[K], '] AsCurrency ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] AsInt64', procedure begin W := VarAsType(V, varInt64); WriteLn('[', Texts[K], '] AsInt64 ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] AsBoolean', procedure begin W := VarAsType(V, varBoolean); WriteLn('[', Texts[K], '] AsBoolean ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] = 0', procedure begin WriteLn('[', Texts[K], '] = 0 ', V = 0, ' <> ', V <> 0, ' < ', V < 0, ' > ', V > 0, ' <= ', V <= 0, ' >= ', V >= 0); end);
    Try1('[' + Texts[K] + '] > 1.5', procedure begin WriteLn('[', Texts[K], '] > 1.5 ', V > 1.5); end);
    W := 'abc';
    Try1('[' + Texts[K] + '] = abc', procedure begin WriteLn('[', Texts[K], '] = abc ', V = W); end);
    W := True;
    Try1('[' + Texts[K] + '] = True', procedure begin WriteLn('[', Texts[K], '] = True ', V = W, ' ', VarToStr(V and W), ' ', VarToStr(V + W)); end);
    Try1('[' + Texts[K] + '] not', procedure begin W := not V; WriteLn('[', Texts[K], '] not ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] -', procedure begin W := -V; WriteLn('[', Texts[K], '] - ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] shl 1', procedure begin W := V shl 1; WriteLn('[', Texts[K], '] shl 1 ', VarType(W), ' ', VarToStr(W)); end);
    Try1('[' + Texts[K] + '] VarSameValue', procedure begin WriteLn('[', Texts[K], '] VarSameValue ', VarSameValue(V, 0), ' ', Ord(VarCompareValue(V, 0))); end);
    Try1('[' + Texts[K] + '] Sqrt', procedure begin WriteLn('[', Texts[K], '] Sqrt ', Sqrt(V)); end);
    Try1('[' + Texts[K] + '] Round', procedure begin WriteLn('[', Texts[K], '] Round ', Round(V), ' ', Trunc(V)); end);
    Try1('[' + Texts[K] + '] Str', procedure var Text: string; begin Str(V, Text); WriteLn('[', Texts[K], '] Str ', Text); end);
  end;
  Reals := [NaN, Infinity, 1e300, 9.3e14, 2.5];
  for K := 0 to High(Reals) do
  begin
    V := Reals[K];
    W := 1.5;
    Try1(FloatToStr(Reals[K]) + ' = C', procedure begin WriteLn(FloatToStr(Reals[K]), ' = C ', V = W, ' ', V < W, ' ', V > W); end);
    Try1(FloatToStr(Reals[K]) + ' + C', procedure begin W := V + W; WriteLn(FloatToStr(Reals[K]), ' + C ', VarType(W), ' ', VarToStr(W)); end);
    W := 1.5;
    Try1(FloatToStr(Reals[K]) + ' * C', procedure begin W := V * W; WriteLn(FloatToStr(Reals[K]), ' * C ', VarType(W), ' ', VarToStr(W)); end);
    Try1(FloatToStr(Reals[K]) + ' C :=', procedure begin C := V; WriteLn(FloatToStr(Reals[K]), ' C := ', CurrToStr(C)); end);
    Try1(FloatToStr(Reals[K]) + ' AsCurrency', procedure begin W := VarAsType(V, varCurrency); WriteLn(FloatToStr(Reals[K]), ' AsCurrency ', VarToStr(W)); end);
    W := 0;
    Try1(FloatToStr(Reals[K]) + ' = 0', procedure begin WriteLn(FloatToStr(Reals[K]), ' = 0 ', V = W, ' ', V < W, ' ', V > W, ' ', VarSameValue(V, W), ' ', Ord(VarCompareValue(V, W))); end);
    W := Reals[K];
    Try1(FloatToStr(Reals[K]) + ' = itself', procedure begin WriteLn(FloatToStr(Reals[K]), ' = itself ', V = W, ' ', VarSameValue(V, W), ' ', Ord(VarCompareValue(V, W))); end);
  end;
  WriteLn('end');
end.

(* Output:
[INF] D                    +Inf
[INF] S                    +Inf
[INF] E                    +Inf
[INF] T                    +Inf
[INF] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF] I 1
[INF] L 1
[INF] U 1
[INF] Q 1
[INF] B 1
[INF] Boolean TRUE
[INF] + 1 5 INF
[INF] * 1.5 6 -922337203685477.5808
[INF] * D 5 INF
[INF] / 2 5 INF
[INF] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[INF] AsDouble 5 INF
[INF] AsSingle 4 INF
[INF] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF] AsInt64 1
[INF] AsBoolean True
[INF] = 0 FALSE <> TRUE < FALSE > TRUE <= FALSE >= TRUE
[INF] > 1.5 [INF] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF] = abc FALSE
[INF] = True TRUE True INF
[INF] not 11 False
[INF] - 5 -INF
[INF] shl 1 3 2
[INF] VarSameValue FALSE 2
[INF] Sqrt                    +Inf
[INF] Round -9223372036854775808 -9223372036854775808
[INF] Str                    +Inf
[-INF] D                    -Inf
[-INF] S                    -Inf
[-INF] E                    -Inf
[-INF] T                    -Inf
[-INF] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-INF] I 1
[-INF] L 1
[-INF] U 1
[-INF] Q 1
[-INF] B 1
[-INF] Boolean TRUE
[-INF] + 1 5 -INF
[-INF] * 1.5 6 -922337203685477.5808
[-INF] * D 5 -INF
[-INF] / 2 5 -INF
[-INF] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[-INF] AsDouble 5 -INF
[-INF] AsSingle 4 -INF
[-INF] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-INF] AsInt64 1
[-INF] AsBoolean True
[-INF] = 0 FALSE <> TRUE < TRUE > FALSE <= TRUE >= FALSE
[-INF] > 1.5 [-INF] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-INF] = abc FALSE
[-INF] = True TRUE True -INF
[-INF] not 11 False
[-INF] - 5 INF
[-INF] shl 1 3 2
[-INF] VarSameValue FALSE 1
[-INF] Sqrt                     Nan
[-INF] Round -9223372036854775808 -9223372036854775808
[-INF] Str                    -Inf
[NAN] D                     Nan
[NAN] S                     Nan
[NAN] E                     Nan
[NAN] T                     Nan
[NAN] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NAN] I 1
[NAN] L 1
[NAN] U 1
[NAN] Q 1
[NAN] B 1
[NAN] Boolean TRUE
[NAN] + 1 5 NAN
[NAN] * 1.5 6 -922337203685477.5808
[NAN] * D 5 NAN
[NAN] / 2 5 NAN
[NAN] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[NAN] AsDouble 5 NAN
[NAN] AsSingle 4 NAN
[NAN] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NAN] AsInt64 1
[NAN] AsBoolean True
[NAN] = 0 TRUE <> FALSE < FALSE > FALSE <= TRUE >= TRUE
[NAN] > 1.5 [NAN] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NAN] = abc FALSE
[NAN] = True TRUE True NAN
[NAN] not 11 False
[NAN] - 5 NAN
[NAN] shl 1 3 2
[NAN] VarSameValue TRUE 0
[NAN] Sqrt                     Nan
[NAN] Round -9223372036854775808 -9223372036854775808
[NAN] Str                     Nan
[inf] D                    +Inf
[inf] S                    +Inf
[inf] E                    +Inf
[inf] T                    +Inf
[inf] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[inf] I 1
[inf] L 1
[inf] U 1
[inf] Q 1
[inf] B 1
[inf] Boolean TRUE
[inf] + 1 5 INF
[inf] * 1.5 6 -922337203685477.5808
[inf] * D 5 INF
[inf] / 2 5 INF
[inf] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[inf] AsDouble 5 INF
[inf] AsSingle 4 INF
[inf] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[inf] AsInt64 1
[inf] AsBoolean True
[inf] = 0 FALSE <> TRUE < FALSE > TRUE <= FALSE >= TRUE
[inf] > 1.5 [inf] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[inf] = abc FALSE
[inf] = True TRUE True INF
[inf] not 11 False
[inf] - 5 -INF
[inf] shl 1 3 2
[inf] VarSameValue FALSE 2
[inf] Sqrt                    +Inf
[inf] Round -9223372036854775808 -9223372036854775808
[inf] Str                    +Inf
[+INF] D                    +Inf
[+INF] S                    +Inf
[+INF] E                    +Inf
[+INF] T                    +Inf
[+INF] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[+INF] I 1
[+INF] L 1
[+INF] U 1
[+INF] Q 1
[+INF] B 1
[+INF] Boolean TRUE
[+INF] + 1 5 INF
[+INF] * 1.5 6 -922337203685477.5808
[+INF] * D 5 INF
[+INF] / 2 5 INF
[+INF] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[+INF] AsDouble 5 INF
[+INF] AsSingle 4 INF
[+INF] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[+INF] AsInt64 1
[+INF] AsBoolean True
[+INF] = 0 FALSE <> TRUE < FALSE > TRUE <= FALSE >= TRUE
[+INF] > 1.5 [+INF] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[+INF] = abc FALSE
[+INF] = True TRUE True INF
[+INF] not 11 False
[+INF] - 5 -INF
[+INF] shl 1 3 2
[+INF] VarSameValue FALSE 2
[+INF] Sqrt                    +Inf
[+INF] Round -9223372036854775808 -9223372036854775808
[+INF] Str                    +Inf
[NaN] D                     Nan
[NaN] S                     Nan
[NaN] E                     Nan
[NaN] T                     Nan
[NaN] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NaN] I 1
[NaN] L 1
[NaN] U 1
[NaN] Q 1
[NaN] B 1
[NaN] Boolean TRUE
[NaN] + 1 5 NAN
[NaN] * 1.5 6 -922337203685477.5808
[NaN] * D 5 NAN
[NaN] / 2 5 NAN
[NaN] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[NaN] AsDouble 5 NAN
[NaN] AsSingle 4 NAN
[NaN] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NaN] AsInt64 1
[NaN] AsBoolean True
[NaN] = 0 TRUE <> FALSE < FALSE > FALSE <= TRUE >= TRUE
[NaN] > 1.5 [NaN] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[NaN] = abc FALSE
[NaN] = True TRUE True NAN
[NaN] not 11 False
[NaN] - 5 NAN
[NaN] shl 1 3 2
[NaN] VarSameValue TRUE 0
[NaN] Sqrt                     Nan
[NaN] Round -9223372036854775808 -9223372036854775808
[NaN] Str                     Nan
[-NAN] D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] S EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] E EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] T EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-NAN] I EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[-NAN] L EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[-NAN] U EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[-NAN] Q EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[-NAN] B EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[-NAN] Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[-NAN] + 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] * 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] * D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] / 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] div 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[-NAN] AsDouble EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] AsSingle EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-NAN] AsInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[-NAN] AsBoolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[-NAN] = 0 [-NAN] = 0 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] > 1.5 [-NAN] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[-NAN] = abc FALSE
[-NAN] = True [-NAN] = True EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[-NAN] not EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[-NAN] - EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] shl 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[-NAN] VarSameValue [-NAN] VarSameValue EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] Sqrt [-NAN] Sqrt EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] Round [-NAN] Round EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[-NAN] Str EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[ INF] D                    +Inf
[ INF] S                    +Inf
[ INF] E                    +Inf
[ INF] T                    +Inf
[ INF] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[ INF] I 1
[ INF] L 1
[ INF] U 1
[ INF] Q 1
[ INF] B 1
[ INF] Boolean TRUE
[ INF] + 1 5 INF
[ INF] * 1.5 6 -922337203685477.5808
[ INF] * D 5 INF
[ INF] / 2 5 INF
[ INF] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[ INF] AsDouble 5 INF
[ INF] AsSingle 4 INF
[ INF] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[ INF] AsInt64 1
[ INF] AsBoolean True
[ INF] = 0 FALSE <> TRUE < FALSE > TRUE <= FALSE >= TRUE
[ INF] > 1.5 [ INF] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[ INF] = abc FALSE
[ INF] = True TRUE True INF
[ INF] not 11 False
[ INF] - 5 -INF
[ INF] shl 1 3 2
[ INF] VarSameValue FALSE 2
[ INF] Sqrt                    +Inf
[ INF] Round -9223372036854775808 -9223372036854775808
[ INF] Str                    +Inf
[  nan] D                     Nan
[  nan] S                     Nan
[  nan] E                     Nan
[  nan] T                     Nan
[  nan] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[  nan] I 1
[  nan] L 1
[  nan] U 1
[  nan] Q 1
[  nan] B 1
[  nan] Boolean TRUE
[  nan] + 1 5 NAN
[  nan] * 1.5 6 -922337203685477.5808
[  nan] * D 5 NAN
[  nan] / 2 5 NAN
[  nan] div 2 EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
[  nan] AsDouble 5 NAN
[  nan] AsSingle 4 NAN
[  nan] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[  nan] AsInt64 1
[  nan] AsBoolean True
[  nan] = 0 TRUE <> FALSE < FALSE > FALSE <= TRUE >= TRUE
[  nan] > 1.5 [  nan] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[  nan] = abc FALSE
[  nan] = True TRUE True NAN
[  nan] not 11 False
[  nan] - 5 NAN
[  nan] shl 1 3 2
[  nan] VarSameValue TRUE 0
[  nan] Sqrt                     Nan
[  nan] Round -9223372036854775808 -9223372036854775808
[  nan] Str                     Nan
[INF ] D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] S EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] E EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] T EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF ] I EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[INF ] L EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[INF ] U EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[INF ] Q EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[INF ] B EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[INF ] Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[INF ] + 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] * 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] * D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] / 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] div 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[INF ] AsDouble EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] AsSingle EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF ] AsInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[INF ] AsBoolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[INF ] = 0 [INF ] = 0 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] > 1.5 [INF ] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[INF ] = abc FALSE
[INF ] = True [INF ] = True EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[INF ] not EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[INF ] - EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] shl 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[INF ] VarSameValue [INF ] VarSameValue EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] Sqrt [INF ] Sqrt EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] Round [INF ] Round EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[INF ] Str EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] S EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] E EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] T EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] C EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[Infinity] I EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[Infinity] L EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[Infinity] U EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[Infinity] Q EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[Infinity] B EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[Infinity] Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[Infinity] + 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] * 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] * D EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] / 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] div 2 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[Infinity] AsDouble EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] AsSingle EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] AsCurrency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[Infinity] AsInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64)
[Infinity] AsBoolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[Infinity] = 0 [Infinity] = 0 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] > 1.5 [Infinity] > 1.5 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
[Infinity] = abc FALSE
[Infinity] = True [Infinity] = True EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[Infinity] not EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
[Infinity] - EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] shl 1 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[Infinity] VarSameValue [Infinity] VarSameValue EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] Sqrt [Infinity] Sqrt EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] Round [Infinity] Round EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[Infinity] Str EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
[1e400] D EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] S EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] E EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] T EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] C EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
[1e400] I EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
[1e400] L EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64)
[1e400] U EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64)
[1e400] Q EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64)
[1e400] B EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
[1e400] Boolean EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean)
[1e400] + 1 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] * 1.5 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] * D EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] / 2 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] div 2 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
[1e400] AsDouble EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] AsSingle EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] AsCurrency EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
[1e400] AsInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64)
[1e400] AsBoolean EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean)
[1e400] = 0 [1e400] = 0 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] > 1.5 [1e400] > 1.5 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
[1e400] = abc FALSE
[1e400] = True [1e400] = True EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean)
[1e400] not EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
[1e400] - EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] shl 1 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
[1e400] VarSameValue [1e400] VarSameValue EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] Sqrt [1e400] Sqrt EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] Round [1e400] Round EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
[1e400] Str EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double)
NAN = C FALSE TRUE FALSE
NAN + C 6 -922337203685476.0808
NAN * C 6 -922337203685477.5808
NAN C := -922337203685477.5808
NAN AsCurrency -922337203685477.5808
NAN = 0 TRUE FALSE FALSE TRUE 0
NAN = itself TRUE TRUE 0
INF = C INF = C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
INF + C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
INF * C 6 -922337203685477.5808
INF C := EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
INF AsCurrency EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
INF = 0 FALSE FALSE TRUE FALSE 2
INF = itself TRUE TRUE 0
1E300 = C 1E300 = C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
1E300 + C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
1E300 * C 6 -922337203685477.5808
1E300 C := EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
1E300 AsCurrency EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
1E300 = 0 FALSE FALSE TRUE FALSE 2
1E300 = itself TRUE TRUE 0
930000000000000 = C 930000000000000 = C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
930000000000000 + C EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
930000000000000 * C 6 -922337203685477.5808
930000000000000 C := EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
930000000000000 AsCurrency EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
930000000000000 = 0 FALSE FALSE TRUE FALSE 2
930000000000000 = itself TRUE TRUE 0
2.5 = C FALSE FALSE TRUE
2.5 + C 6 4
2.5 * C 6 3.75
2.5 C := 2.5
2.5 AsCurrency 2.5
2.5 = 0 FALSE FALSE TRUE FALSE 2
2.5 = itself TRUE TRUE 0
end
*)
