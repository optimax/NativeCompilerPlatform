program ImplicitOperatorChoice;

{ A record's class operators Implicit chosen as dcc64 37.0 chooses them (TO-DO-PAS "Native Pascal: A Record's Implicit
  Operators Beside One to a Set"). Vcl.Graphics' TTextFormatFlags has operators to and from the set TTextFormat and to
  and from TDrawTextFlags, an alias of Cardinal, and the VCL casts a Cardinal to it and passes it where a Cardinal is
  wanted. dcc64 takes the operator to the type wanted, else the one whose result converts to it best, in its own order of
  the integer types (to a Word or an Int64 the one to Cardinal before the one to Integer); a value to the record by the
  operator whose parameter takes it best, an untyped integer constant by its value; in a typecast an Explicit operator
  before an Implicit one that ranks alike, and its own typecast where two operators rank alike. Here: records with
  operators to and from a set, Cardinal, an alias of it, a distinct type of it, Integer, ShortInt and another record, in
  assignments both ways, typecasts, arguments of routines of each type and of overloads, a bracketed list as an argument,
  and expressions of an operator's value. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TFormatFlag = (ffLeft, ffCenter, ffRight);
  TFormat = set of TFormatFlag;
  TDrawFlags = Cardinal;
  TDistinct = type Cardinal;

  TOther = record
    V: Cardinal;
  end;

  { Vcl.Graphics' TTextFormatFlags' shape: a set, and an alias of Cardinal. }
  TFlags = record
    Value: Cardinal;
    class operator Implicit(Value: TFormat): TFlags;
    class operator Implicit(Value: TFlags): TFormat;
    class operator Implicit(Value: TDrawFlags): TFlags;
    class operator Implicit(Value: TFlags): TDrawFlags;
  end;

  { A set, Cardinal and Integer. }
  TWide = record
    Value: Cardinal;
    class operator Implicit(Value: TFormat): TWide;
    class operator Implicit(Value: TWide): TFormat;
    class operator Implicit(Value: Cardinal): TWide;
    class operator Implicit(Value: TWide): Cardinal;
    class operator Implicit(Value: Integer): TWide;
    class operator Implicit(Value: TWide): Integer;
  end;

  { Cardinal and a distinct type of it, which convert alike to and from other integers. }
  TTwin = record
    Value: Cardinal;
    class operator Implicit(Value: Cardinal): TTwin;
    class operator Implicit(Value: TTwin): Cardinal;
    class operator Implicit(Value: TDistinct): TTwin;
    class operator Implicit(Value: TTwin): TDistinct;
  end;

  { A set, Integer, a distinct type of Cardinal and another record. }
  TMixed = record
    Value: Cardinal;
    class operator Implicit(Value: TFormat): TMixed;
    class operator Implicit(Value: TMixed): TFormat;
    class operator Implicit(Value: Integer): TMixed;
    class operator Implicit(Value: TMixed): Integer;
    class operator Implicit(Value: TDistinct): TMixed;
    class operator Implicit(Value: TMixed): TDistinct;
    class operator Implicit(Value: TOther): TMixed;
    class operator Implicit(Value: TMixed): TOther;
  end;

  { ShortInt and Integer: an untyped constant goes by its value. }
  TSmall = record
    Value: Integer;
    class operator Implicit(Value: ShortInt): TSmall;
    class operator Implicit(Value: Integer): TSmall;
  end;

  { Explicit and Implicit operators in typecasts. }
  TCast = record
    Value: Integer;
    class operator Explicit(Value: TCast): Cardinal;
    class operator Implicit(Value: TCast): Integer;
    class operator Explicit(Value: Word): TCast;
    class operator Implicit(Value: Integer): TCast;
  end;

class operator TFlags.Implicit(Value: TFormat): TFlags;
begin
  Write(' TFlags<TFormat');
  Result.Value := 100;
  if ffCenter in Value then Inc(Result.Value, 2);
end;

class operator TFlags.Implicit(Value: TFlags): TFormat;
begin
  Write(' TFlags>TFormat');
  Result := [];
  if Value.Value and 2 <> 0 then Include(Result, ffCenter);
  if Value.Value and 4 <> 0 then Include(Result, ffRight);
end;

class operator TFlags.Implicit(Value: TDrawFlags): TFlags;
begin
  Write(' TFlags<TDrawFlags');
  Result.Value := Value;
end;

class operator TFlags.Implicit(Value: TFlags): TDrawFlags;
begin
  Write(' TFlags>TDrawFlags');
  Result := Value.Value;
end;

class operator TWide.Implicit(Value: TFormat): TWide;
begin
  Write(' TWide<TFormat');
  Result.Value := 200;
end;

class operator TWide.Implicit(Value: TWide): TFormat;
begin
  Write(' TWide>TFormat');
  Result := [ffRight];
end;

class operator TWide.Implicit(Value: Cardinal): TWide;
begin
  Write(' TWide<Cardinal');
  Result.Value := Value;
end;

class operator TWide.Implicit(Value: TWide): Cardinal;
begin
  Write(' TWide>Cardinal');
  Result := Value.Value;
end;

class operator TWide.Implicit(Value: Integer): TWide;
begin
  Write(' TWide<Integer');
  Result.Value := Value + 1000;
end;

class operator TWide.Implicit(Value: TWide): Integer;
begin
  Write(' TWide>Integer');
  Result := Value.Value + 10;
end;

class operator TTwin.Implicit(Value: Cardinal): TTwin;
begin
  Write(' TTwin<Cardinal');
  Result.Value := Value;
end;

class operator TTwin.Implicit(Value: TTwin): Cardinal;
begin
  Write(' TTwin>Cardinal');
  Result := Value.Value;
end;

class operator TTwin.Implicit(Value: TDistinct): TTwin;
begin
  Write(' TTwin<TDistinct');
  Result.Value := Value + 2000;
end;

class operator TTwin.Implicit(Value: TTwin): TDistinct;
begin
  Write(' TTwin>TDistinct');
  Result := Value.Value + 20;
end;

class operator TMixed.Implicit(Value: TFormat): TMixed;
begin
  Write(' TMixed<TFormat');
  Result.Value := 300;
end;

class operator TMixed.Implicit(Value: TMixed): TFormat;
begin
  Write(' TMixed>TFormat');
  Result := [ffLeft, ffRight];
end;

class operator TMixed.Implicit(Value: Integer): TMixed;
begin
  Write(' TMixed<Integer');
  Result.Value := Value + 1000;
end;

class operator TMixed.Implicit(Value: TMixed): Integer;
begin
  Write(' TMixed>Integer');
  Result := Value.Value + 10;
end;

class operator TMixed.Implicit(Value: TDistinct): TMixed;
begin
  Write(' TMixed<TDistinct');
  Result.Value := Value + 2000;
end;

class operator TMixed.Implicit(Value: TMixed): TDistinct;
begin
  Write(' TMixed>TDistinct');
  Result := Value.Value + 20;
end;

class operator TMixed.Implicit(Value: TOther): TMixed;
begin
  Write(' TMixed<TOther');
  Result.Value := Value.V + 3000;
end;

class operator TMixed.Implicit(Value: TMixed): TOther;
begin
  Write(' TMixed>TOther');
  Result.V := Value.Value + 30;
end;

class operator TSmall.Implicit(Value: ShortInt): TSmall;
begin
  Write(' TSmall<ShortInt');
  Result.Value := Value;
end;

class operator TSmall.Implicit(Value: Integer): TSmall;
begin
  Write(' TSmall<Integer');
  Result.Value := Value;
end;

class operator TCast.Explicit(Value: TCast): Cardinal;
begin
  Write(' TCast>>Cardinal');
  Result := Value.Value;
end;

class operator TCast.Implicit(Value: TCast): Integer;
begin
  Write(' TCast>Integer');
  Result := Value.Value;
end;

class operator TCast.Explicit(Value: Word): TCast;
begin
  Write(' TCast<<Word');
  Result.Value := Value;
end;

class operator TCast.Implicit(Value: Integer): TCast;
begin
  Write(' TCast<Integer');
  Result.Value := Value;
end;

function FormatText(S: TFormat): string;
var
  Flag: TFormatFlag;
begin
  Result := '[';
  for Flag in S do
  begin
    if Length(Result) > 1 then Result := Result + ',';
    Result := Result + Chr(Ord('a') + Ord(Flag));
  end;
  Result := Result + ']';
end;

procedure TakeCardinal(V: Cardinal);
begin
  Write(' TakeCardinal ', V);
end;

procedure TakeConstCardinal(const V: Cardinal);
begin
  Write(' TakeConstCardinal ', V);
end;

procedure TakeFormat(S: TFormat);
begin
  Write(' TakeFormat ', FormatText(S));
end;

procedure TakeInteger(V: Integer);
begin
  Write(' TakeInteger ', V);
end;

procedure TakeWord(V: Word);
begin
  Write(' TakeWord ', V);
end;

procedure TakeInt64(V: Int64);
begin
  Write(' TakeInt64 ', V);
end;

procedure TakeDistinct(V: TDistinct);
begin
  Write(' TakeDistinct ', V);
end;

procedure TakeOther(O: TOther);
begin
  Write(' TakeOther ', O.V);
end;

procedure TakeFlags(F: TFlags);
begin
  Write(' TakeFlags ', F.Value);
end;

procedure TakeMixed(M: TMixed);
begin
  Write(' TakeMixed ', M.Value);
end;

{ Overloads, each taking a record by an operator. }
procedure Choose(V: Integer); overload;
begin
  Write(' Choose(Integer) ', V);
end;

procedure Choose(V: Int64); overload;
begin
  Write(' Choose(Int64) ', V);
end;

procedure Pick(V: Word); overload;
begin
  Write(' Pick(Word) ', V);
end;

procedure Pick(S: TFormat); overload;
begin
  Write(' Pick(TFormat) ', FormatText(S));
end;

procedure Prefer(V: Int64); overload;
begin
  Write(' Prefer(Int64) ', V);
end;

procedure Prefer(V: UInt64); overload;
begin
  Write(' Prefer(UInt64) ', V);
end;

procedure Mark(V: Cardinal); overload;
begin
  Write(' Mark(Cardinal) ', V);
end;

procedure Mark(V: TDistinct); overload;
begin
  Write(' Mark(TDistinct) ', V);
end;

procedure Mark(O: TOther); overload;
begin
  Write(' Mark(TOther) ', O.V);
end;

{ A record beside a type it converts from. }
procedure Flags(F: TFlags); overload;
begin
  Write(' Flags(TFlags) ', F.Value);
end;

procedure Flags(V: Cardinal); overload;
begin
  Write(' Flags(Cardinal) ', V);
end;

var
  C: Cardinal;
  D: TDrawFlags;
  S: TFormat;
  I: Integer;
  T: TDistinct;
  O: TOther;
  W: Word;
  B: Byte;
  L: Int64;
  F: TFlags;
  Wide: TWide;
  Twin: TTwin;
  M: TMixed;
  Small: TSmall;
  Cast: TCast;
  Inside: Boolean;
begin
  C := 21; S := [ffCenter]; I := -5; T := 7; O.V := 9; W := 13; B := 15; L := 17;

  Writeln('-- TFlags: a set and an alias of Cardinal');
  Write('F := C'); F := C; Writeln(' = ', F.Value);
  Write('F := S'); F := S; Writeln(' = ', F.Value);
  Write('F := [ffRight]'); F := [ffRight]; Writeln(' = ', F.Value);
  Write('F := []'); F := []; Writeln(' = ', F.Value);
  Write('F := I'); F := I; Writeln(' = ', F.Value);
  Write('F := W'); F := W; Writeln(' = ', F.Value);
  Write('F := 6'); F := 6; Writeln(' = ', F.Value);
  Write('C := F'); C := F; Writeln(' = ', C);
  Write('D := F'); D := F; Writeln(' = ', D);
  Write('S := F'); S := F; Writeln(' = ', FormatText(S));
  Write('I := F'); I := F; Writeln(' = ', I);
  Write('W := F'); W := F; Writeln(' = ', W);
  Write('L := F'); L := F; Writeln(' = ', L);
  Write('F := TFlags(C)'); F := TFlags(C); Writeln(' = ', F.Value);
  Write('F := TFlags(S)'); F := TFlags(S); Writeln(' = ', F.Value);
  Write('F := TFlags(B)'); F := TFlags(B); Writeln(' = ', F.Value);
  Write('C := Cardinal(F)'); C := Cardinal(F); Writeln(' = ', C);
  Write('S := TFormat(F)'); S := TFormat(F); Writeln(' = ', FormatText(S));
  Write('B := Byte(F)'); B := Byte(F); Writeln(' = ', B);
  Write('O := TOther(F)'); O := TOther(F); Writeln(' = ', O.V);
  Write('TakeCardinal(F)'); TakeCardinal(F); Writeln;
  Write('TakeConstCardinal(F)'); TakeConstCardinal(F); Writeln;
  Write('TakeFormat(F)'); TakeFormat(F); Writeln;
  Write('TakeInteger(F)'); TakeInteger(F); Writeln;
  Write('TakeInt64(F)'); TakeInt64(F); Writeln;
  Write('TakeCardinal(TFlags(S))'); TakeCardinal(TFlags(S)); Writeln;
  Write('TakeFormat(TFlags(C))'); TakeFormat(TFlags(C)); Writeln;
  Write('TakeFlags(C)'); TakeFlags(C); Writeln;
  Write('TakeFlags(S)'); TakeFlags(S); Writeln;
  Write('TakeFlags([ffCenter])'); TakeFlags([ffCenter]); Writeln;
  Write('TakeFlags(5)'); TakeFlags(5); Writeln;
  Write('Choose(F)'); Choose(F); Writeln;
  Write('Pick(F)'); Pick(F); Writeln;
  Write('Prefer(F)'); Prefer(F); Writeln;
  Write('Mark(F)'); Mark(F); Writeln;
  Write('Flags(C)'); Flags(C); Writeln;
  Write('Flags(S)'); Flags(S); Writeln;
  Write('Flags([ffLeft])'); Flags([ffLeft]); Writeln;
  Write('Flags(I)'); Flags(I); Writeln;
  Write('TFormat(F) + [ffLeft]'); S := TFormat(F) + [ffLeft]; Writeln(' = ', FormatText(S));
  Write('Cardinal(F) or 1'); C := Cardinal(F) or 1; Writeln(' = ', C);
  Write('ffCenter in TFormat(F)'); Inside := ffCenter in TFormat(F); Writeln(' = ', Inside);
  Write('Cardinal(TFlags(S)) + 1'); C := Cardinal(TFlags(S)) + 1; Writeln(' = ', C);
  Write('TFormat(TFlags(C or 4))'); S := TFormat(TFlags(C or 4)); Writeln(' = ', FormatText(S));

  Writeln('-- TWide: a set, Cardinal and Integer');
  C := 21; I := -5; W := 13; B := 15; L := 17;
  Write('Wide := C'); Wide := C; Writeln(' = ', Wide.Value);
  Write('Wide := I'); Wide := I; Writeln(' = ', Wide.Value);
  Write('Wide := W'); Wide := W; Writeln(' = ', Wide.Value);
  Write('Wide := B'); Wide := B; Writeln(' = ', Wide.Value);
  Write('Wide := L'); Wide := L; Writeln(' = ', Wide.Value);
  Write('Wide := T'); Wide := T; Writeln(' = ', Wide.Value);
  Write('Wide := 5'); Wide := 5; Writeln(' = ', Wide.Value);
  Write('Wide := 3000000000'); Wide := 3000000000; Writeln(' = ', Wide.Value);
  Write('Wide := [ffLeft]'); Wide := [ffLeft]; Writeln(' = ', Wide.Value);
  Wide.Value := 40;
  Write('C := Wide'); C := Wide; Writeln(' = ', C);
  Write('I := Wide'); I := Wide; Writeln(' = ', I);
  Write('S := Wide'); S := Wide; Writeln(' = ', FormatText(S));
  Write('W := Wide'); W := Wide; Writeln(' = ', W);
  Write('B := Wide'); B := Wide; Writeln(' = ', B);
  Write('L := Wide'); L := Wide; Writeln(' = ', L);
  Write('T := Wide'); T := Wide; Writeln(' = ', T);
  Write('W := Word(Wide)'); W := Word(Wide); Writeln(' = ', W);
  Write('L := Int64(Wide)'); L := Int64(Wide); Writeln(' = ', L);
  Write('I := Integer(Wide)'); I := Integer(Wide); Writeln(' = ', I);
  Write('Wide := TWide(W)'); Wide := TWide(W); Writeln(' = ', Wide.Value);
  Write('Wide := TWide(L)'); Wide := TWide(L); Writeln(' = ', Wide.Value);
  Wide.Value := 40;
  Write('TakeWord(Wide)'); TakeWord(Wide); Writeln;
  Write('TakeInt64(Wide)'); TakeInt64(Wide); Writeln;
  Write('TakeDistinct(Wide)'); TakeDistinct(Wide); Writeln;
  Write('Choose(Wide)'); Choose(Wide); Writeln;
  Write('Prefer(Wide)'); Prefer(Wide); Writeln;
  Write('Pick(Wide)'); Pick(Wide); Writeln;
  Write('Mark(Wide)'); Mark(Wide); Writeln;

  Writeln('-- TTwin: Cardinal and a distinct type of it');
  C := 21; T := 7;
  Write('Twin := C'); Twin := C; Writeln(' = ', Twin.Value);
  Write('Twin := T'); Twin := T; Writeln(' = ', Twin.Value);
  Write('C := Twin'); C := Twin; Writeln(' = ', C);
  Write('T := Twin'); T := Twin; Writeln(' = ', T);
  Write('Twin := TTwin(I)'); I := 66; Twin := TTwin(I); Writeln(' = ', Twin.Value);
  Write('I := Integer(Twin)'); I := Integer(Twin); Writeln(' = ', I);

  Writeln('-- TMixed: a set, Integer, a distinct type and another record');
  C := 21; I := -5; O.V := 9; W := 13; L := 17;
  Write('M := C'); M := C; Writeln(' = ', M.Value);
  Write('M := I'); M := I; Writeln(' = ', M.Value);
  Write('M := W'); M := W; Writeln(' = ', M.Value);
  Write('M := L'); M := L; Writeln(' = ', M.Value);
  Write('M := O'); M := O; Writeln(' = ', M.Value);
  Write('M := 3000000000'); M := 3000000000; Writeln(' = ', M.Value);
  M.Value := 50;
  Write('C := M'); C := M; Writeln(' = ', C);
  Write('W := M'); W := M; Writeln(' = ', W);
  Write('L := M'); L := M; Writeln(' = ', L);
  Write('O := M'); O := M; Writeln(' = ', O.V);
  Write('O := TOther(M)'); O := TOther(M); Writeln(' = ', O.V);
  Write('M := TMixed(O)'); M := TMixed(O); Writeln(' = ', M.Value);
  M.Value := 50;
  Write('TakeOther(M)'); TakeOther(M); Writeln;
  Write('TakeMixed(O)'); TakeMixed(O); Writeln;
  Write('TakeMixed([ffLeft])'); TakeMixed([ffLeft]); Writeln;
  Write('Choose(M)'); Choose(M); Writeln;

  Writeln('-- TSmall: a constant by its value');
  Write('Small := 5'); Small := 5; Writeln(' = ', Small.Value);
  Write('Small := -100'); Small := -100; Writeln(' = ', Small.Value);
  Write('Small := 200'); Small := 200; Writeln(' = ', Small.Value);
  Write('Small := Integer(5)'); Small := Integer(5); Writeln(' = ', Small.Value);
  Write('Small := TSmall(7)'); Small := TSmall(7); Writeln(' = ', Small.Value);
  Write('Small := TSmall(I)'); Small := TSmall(I); Writeln(' = ', Small.Value);

  Writeln('-- TCast: Explicit and Implicit in typecasts');
  Cast.Value := 9;
  Write('C := Cardinal(Cast)'); C := Cardinal(Cast); Writeln(' = ', C);
  Write('I := Integer(Cast)'); I := Integer(Cast); Writeln(' = ', I);
  Write('W := Word(Cast)'); W := Word(Cast); Writeln(' = ', W);
  Write('L := Int64(Cast)'); L := Int64(Cast); Writeln(' = ', L);
  Write('C := Cast'); C := Cast; Writeln(' = ', C);
  W := 3; C := 4;
  Write('Cast := TCast(W)'); Cast := TCast(W); Writeln(' = ', Cast.Value);
  Write('Cast := TCast(C)'); Cast := TCast(C); Writeln(' = ', Cast.Value);
  Write('Cast := W'); Cast := W; Writeln(' = ', Cast.Value);
end.

(* Output:
-- TFlags: a set and an alias of Cardinal
F := C TFlags<TDrawFlags = 21
F := S TFlags<TFormat = 102
F := [ffRight] TFlags<TFormat = 100
F := [] TFlags<TFormat = 100
F := I TFlags<TDrawFlags = 4294967291
F := W TFlags<TDrawFlags = 13
F := 6 TFlags<TDrawFlags = 6
C := F TFlags>TDrawFlags = 6
D := F TFlags>TDrawFlags = 6
S := F TFlags>TFormat = [b,c]
I := F TFlags>TDrawFlags = 6
W := F TFlags>TDrawFlags = 6
L := F TFlags>TDrawFlags = 6
F := TFlags(C) TFlags<TDrawFlags = 6
F := TFlags(S) TFlags<TFormat = 102
F := TFlags(B) TFlags<TDrawFlags = 15
C := Cardinal(F) TFlags>TDrawFlags = 15
S := TFormat(F) TFlags>TFormat = [b,c]
B := Byte(F) TFlags>TDrawFlags = 15
O := TOther(F) = 15
TakeCardinal(F) TFlags>TDrawFlags TakeCardinal 15
TakeConstCardinal(F) TFlags>TDrawFlags TakeConstCardinal 15
TakeFormat(F) TFlags>TFormat TakeFormat [b,c]
TakeInteger(F) TFlags>TDrawFlags TakeInteger 15
TakeInt64(F) TFlags>TDrawFlags TakeInt64 15
TakeCardinal(TFlags(S)) TFlags<TFormat TFlags>TDrawFlags TakeCardinal 102
TakeFormat(TFlags(C)) TFlags<TDrawFlags TFlags>TFormat TakeFormat [b,c]
TakeFlags(C) TFlags<TDrawFlags TakeFlags 15
TakeFlags(S) TFlags<TFormat TakeFlags 102
TakeFlags([ffCenter]) TFlags<TFormat TakeFlags 102
TakeFlags(5) TFlags<TDrawFlags TakeFlags 5
Choose(F) TFlags>TDrawFlags Choose(Int64) 15
Pick(F) TFlags>TFormat Pick(TFormat) [b,c]
Prefer(F) TFlags>TDrawFlags Prefer(Int64) 15
Mark(F) TFlags>TDrawFlags Mark(Cardinal) 15
Flags(C) Flags(Cardinal) 15
Flags(S) TFlags<TFormat Flags(TFlags) 102
Flags([ffLeft]) TFlags<TFormat Flags(TFlags) 100
Flags(I) Flags(Cardinal) 6
TFormat(F) + [ffLeft] TFlags>TFormat = [a,b,c]
Cardinal(F) or 1 TFlags>TDrawFlags = 15
ffCenter in TFormat(F) TFlags>TFormat = TRUE
Cardinal(TFlags(S)) + 1 TFlags<TFormat TFlags>TDrawFlags = 103
TFormat(TFlags(C or 4)) TFlags<TDrawFlags TFlags>TFormat = [b,c]
-- TWide: a set, Cardinal and Integer
Wide := C TWide<Cardinal = 21
Wide := I TWide<Integer = 995
Wide := W TWide<Integer = 1013
Wide := B TWide<Integer = 1015
Wide := L TWide<Cardinal = 17
Wide := T TWide<Cardinal = 7
Wide := 5 TWide<Integer = 1005
Wide := 3000000000 TWide<Cardinal = 3000000000
Wide := [ffLeft] TWide<TFormat = 200
C := Wide TWide>Cardinal = 40
I := Wide TWide>Integer = 50
S := Wide TWide>TFormat = [c]
W := Wide TWide>Cardinal = 40
B := Wide TWide>Cardinal = 40
L := Wide TWide>Cardinal = 40
T := Wide TWide>Cardinal = 40
W := Word(Wide) TWide>Cardinal = 40
L := Int64(Wide) TWide>Cardinal = 40
I := Integer(Wide) TWide>Integer = 50
Wide := TWide(W) TWide<Integer = 1040
Wide := TWide(L) TWide<Cardinal = 40
TakeWord(Wide) TWide>Cardinal TakeWord 40
TakeInt64(Wide) TWide>Cardinal TakeInt64 40
TakeDistinct(Wide) TWide>Cardinal TakeDistinct 40
Choose(Wide) TWide>Integer Choose(Integer) 50
Prefer(Wide) TWide>Cardinal Prefer(Int64) 40
Pick(Wide) TWide>TFormat Pick(TFormat) [c]
Mark(Wide) TWide>Cardinal Mark(Cardinal) 40
-- TTwin: Cardinal and a distinct type of it
Twin := C TTwin<Cardinal = 21
Twin := T TTwin<TDistinct = 2007
C := Twin TTwin>Cardinal = 2007
T := Twin TTwin>TDistinct = 2027
Twin := TTwin(I) = 66
I := Integer(Twin) = 66
-- TMixed: a set, Integer, a distinct type and another record
M := C TMixed<TDistinct = 2021
M := I TMixed<Integer = 995
M := W TMixed<Integer = 1013
M := L TMixed<TDistinct = 2017
M := O TMixed<TOther = 3009
M := 3000000000 TMixed<TDistinct = 3000002000
C := M TMixed>TDistinct = 70
W := M TMixed>TDistinct = 70
L := M TMixed>TDistinct = 70
O := M TMixed>TOther = 80
O := TOther(M) TMixed>TOther = 80
M := TMixed(O) TMixed<TOther = 3080
TakeOther(M) TMixed>TOther TakeOther 80
TakeMixed(O) TMixed<TOther TakeMixed 3080
TakeMixed([ffLeft]) TMixed<TFormat TakeMixed 300
Choose(M) TMixed>Integer Choose(Integer) 60
-- TSmall: a constant by its value
Small := 5 TSmall<ShortInt = 5
Small := -100 TSmall<ShortInt = -100
Small := 200 TSmall<Integer = 200
Small := Integer(5) TSmall<Integer = 5
Small := TSmall(7) TSmall<ShortInt = 7
Small := TSmall(I) TSmall<Integer = -5
-- TCast: Explicit and Implicit in typecasts
C := Cardinal(Cast) TCast>>Cardinal = 9
I := Integer(Cast) TCast>Integer = 9
W := Word(Cast) TCast>>Cardinal = 9
L := Int64(Cast) TCast>>Cardinal = 9
C := Cast TCast>Integer = 9
Cast := TCast(W) TCast<<Word = 3
Cast := TCast(C) TCast<Integer = 4
Cast := W TCast<Integer = 3
*)
