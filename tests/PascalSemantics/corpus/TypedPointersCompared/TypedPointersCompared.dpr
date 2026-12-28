program TypedPointersCompared;

{$APPTYPE CONSOLE}

{ Typed pointers compared for equality, typed addresses off and on, as dcc64 37.0 compares them (TO-DO-PAS "Native
  Pascal: Typed Pointers of Different Types Compared", its probes), in the main block, a routine and a method: those
  neither of which goes to the other are E2010 naming both, two of no name E2008; with typed addresses on, pointers of
  one target compared, @X too, and of another target not (@I = PB E2010 'Pointer' and 'PByte', @I = @R.D E2008); a
  generic instance's pointer to its type parameter beside a declared pointer with them off E2010 '^T', beside one of no
  name and with them on compared; an alias, an untyped Pointer and nil compared. dcc64's lines. Written for these
  checks. }

type
  PA = ^Integer;
  PIntA = PInteger;
  TBox<T> = record P: ^T; end;
  TRec = record D: Double; end;
  TC = class
    PI: PInteger;
    function Same(PB: PByte; X: PA): Boolean;
  end;

function TC.Same(PB: PByte; X: PA): Boolean;
begin
  Result := (PI = PB) or (X = PI);
end;

procedure Under(PC: PChar; PAC: PAnsiChar; PI: PInteger);
var
  I: Integer;
begin
{$T+}
  if PC = PAC then WriteLn;
  if @I = PI then WriteLn;
  if @I = PC then WriteLn;
{$T-}
end;

var
  X: PA; PI: PInteger; PIA: PIntA; PB: PByte; PC: PChar; PW: PWideChar; PAC: PAnsiChar; P: Pointer;
  Q, Q1: ^Integer; Q2: ^Integer; I: Integer; R: TRec; B1: TBox<Integer>; B: Boolean;
begin
  B := X = PI;
  B := Q = Q2;
  B := Q = Q1;
  B := PI = PIA;
  B := PC = PW;
  B := @I = PB;
  B := @I = PI;
  B := B1.P = PI;
  B := B1.P = Q;
  B := B1.P = P;
  B := PI = nil;
{$T+}
  B := X = PI;
  B := Q = Q2;
  B := Q = PI;
  B := @I = PB;
  B := @I = PI;
  B := @I = X;
  B := @I = @R.D;
  B := @I = Q;
  B := B1.P = PI;
  B := PC = PAC;
  B := PI = PB;
{$T-}
  B := PI <> PB;
  B := PI = PAC;
  if B then WriteLn;
end.
