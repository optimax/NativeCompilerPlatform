program TypedPointersApart;

{$APPTYPE CONSOLE}

// Typed pointer types of one target declared apart, given to each other under {$T+} and chosen among overloads by the
// switch, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: E2010 for Typed Pointers of One Target Declared Apart").

(* Output:
{$T-} PA: Pointer
{$T-} ^Integer: Pointer
{$T-} PInteger: PInteger
{$T-} alias: PInteger
{$T-} @I: Pointer
{$T+} PA: PInteger
{$T+} ^Integer: PInteger
{$T+} PInteger: PInteger
{$T+} @I: PInteger
{$T+} X := PI: 7
{$T+} Q := Q2: 8
{$T+} PL := PI: 9
{$T+} R := R2: 10
{$T-} declared together: 11
{$T-} object descendant: 12
{$T+} argument: 13
{$T+} result: 14
*)

type
  PA = ^Integer;
  PB = PInteger;
  PL = ^Longint;
  TRec = record
    X: Integer;
  end;
  PRec = ^TRec;
  PRec2 = ^TRec;
  TObj = object
    X: Integer;
  end;
  TObj2 = object(TObj)
    Y: Integer;
  end;
  PObj = ^TObj;
  PObj2 = ^TObj2;

procedure Over(const Title: string; P: Pointer); overload;
begin
  Writeln(Title, ': Pointer');
end;

procedure Over(const Title: string; P: PInteger); overload;
begin
  Writeln(Title, ': PInteger');
end;

{$T+}
procedure TakeA(P: PA);
begin
  Writeln('{$T+} argument: ', P^);
end;

function Back(P: PInteger): PA;
begin
  Result := P;
end;
{$T-}

var
  I: Integer;
  X: PA;
  PI: PInteger;
  B: PB;
  Q, Q2: ^Integer;
  Q3, Q4: ^Integer;
  L: PL;
  Rec: TRec;
  R: PRec;
  R2: PRec2;
  Obj: TObj2;
  O: PObj;
  O2: PObj2;

begin
  PI := @I;
  X := PA(PI);
  Q := Pointer(PI);
  B := PI;
  Over('{$T-} PA', X);
  Over('{$T-} ^Integer', Q);
  Over('{$T-} PInteger', PI);
  Over('{$T-} alias', B);
  Over('{$T-} @I', @I);
  {$T+}
  Over('{$T+} PA', X);
  Over('{$T+} ^Integer', Q);
  Over('{$T+} PInteger', PI);
  Over('{$T+} @I', @I);
  X := nil;
  X := PI;
  X^ := 7;
  Writeln('{$T+} X := PI: ', I);
  Q2 := PI;
  Q := Q2;
  Q^ := 8;
  Writeln('{$T+} Q := Q2: ', I);
  L := PI;
  L^ := 9;
  Writeln('{$T+} PL := PI: ', I);
  R2 := @Rec;
  R := R2;
  R^.X := 10;
  Writeln('{$T+} R := R2: ', Rec.X);
  {$T-}
  Q4 := Pointer(PI);
  Q3 := Q4;
  Q3^ := 11;
  Writeln('{$T-} declared together: ', I);
  Obj.X := 12;
  O2 := @Obj;
  O := O2;
  Writeln('{$T-} object descendant: ', O^.X);
  I := 13;
  TakeA(PA(PI));
  I := 14;
  Writeln('{$T+} result: ', Back(PI)^);
end.
