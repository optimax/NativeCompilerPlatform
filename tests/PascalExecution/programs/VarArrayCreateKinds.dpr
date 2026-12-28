program VarArrayCreateKinds;

{ VarArrayCreate of each kind, as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarArrayCreate of Each Kind as dcc64's"): an
  array of OLE's kinds of a safe array, varSmallint to varUnknown (varDispatch and varError among them) and varShortInt
  to varUInt64, its elements its kind's zero (a nil Unknown or Dispatch, the Error 0); EVariantArrayCreateError for
  Empty, Null, varString, varUString, varAny, any other number, a kind with varArray or varByRef, and more than 64
  dimensions; a value stored into an array of Unknowns, Dispatches or Errors converted as dcc64's converts it (Empty a
  nil Unknown or Dispatch, an Unknown never a Dispatch, nothing but an Error an Error), the elements read, converted and
  given to VarArrayRedim and VarArrayOf. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Element(const Title: string; const E: Variant);
begin
  Write(Title, '=', VarTypeAsText(VarType(E)), ' empty=', VarIsEmpty(E), ' clear=', VarIsClear(E));
  try
    Write(' text="', VarToStr(E), '"');
  except
    on X: Exception do Write(' text ', X.ClassName, ': ', X.Message);
  end;
  try
    Write(' int=', Integer(VarAsType(E, varInteger)));
  except
    on X: Exception do Write(' int ', X.ClassName, ': ', X.Message);
  end;
end;

procedure Kind(K: Integer);
var
  A: Variant;
begin
  Write('kind $', IntToHex(K, 4), ': ');
  try
    A := VarArrayCreate([0, 1], K);
    Write(VarTypeAsText(VarType(A)), ' $', IntToHex(VarType(A), 4), ' [', VarArrayLowBound(A, 1), '..',
      VarArrayHighBound(A, 1), '] ');
    Element('e0', A[0]);
  except
    on X: Exception do Write(X.ClassName, ': ', X.Message);
  end;
  WriteLn;
end;

procedure Bounds(const Title: string; const B: array of Integer; K: TVarType);
var
  A: Variant;
  I: Integer;
begin
  Write(Title, ': ');
  try
    A := VarArrayCreate(B, K);
    Write(VarTypeAsText(VarType(A)), ' dims=', VarArrayDimCount(A));
    for I := 1 to VarArrayDimCount(A) do
      if I <= 3 then
        Write(' [', VarArrayLowBound(A, I), '..', VarArrayHighBound(A, I), ']');
  except
    on X: Exception do Write(X.ClassName, ': ', X.Message);
  end;
  WriteLn;
end;

procedure Dims(N: Integer; K: TVarType);
var
  B: array of Integer;
begin
  SetLength(B, 2 * N);
  Bounds(IntToStr(N) + ' dims of ' + VarTypeAsText(K), B, K);
end;

procedure Put(const Title: string; var A: Variant; const Value: Variant);
begin
  Write('  put ', Title, ' (', VarTypeAsText(VarType(Value)), '): ');
  try
    A[0] := Value;
    Write('ok ', VarTypeAsText(VarType(A[0])), ' clear=', VarIsClear(A[0]));
  except
    on X: Exception do Write(X.ClassName, ': ', X.Message);
  end;
  WriteLn;
end;

procedure Stores(K: TVarType);
var
  A, U, N, I, S, D, C: Variant;
  Intf: IInterface;
begin
  WriteLn('stores into an array of ', VarTypeAsText(K));
  A := VarArrayCreate([0, 2], K);
  U := Unassigned;
  N := Null;
  I := 7;
  S := 'abc';
  D := 2.5;
  C := Currency(1.25);
  Put('unassigned', A, U);
  Put('null', A, N);
  Put('int', A, I);
  Put('str', A, S);
  Put('double', A, D);
  Put('curr', A, C);
  Put('true', A, True);
  Put('element', A, A[1]);
  Intf := TInterfacedObject.Create;
  Put('intf', A, Intf);
  Intf := nil;
  VarArrayRedim(A, 4);
  Write('  redim to ', VarArrayHighBound(A, 1), ': ');
  Element('e4', A[4]);
  WriteLn;
  A := VarArrayCreate([1, 2, 0, 1], K);
  Write('  two dimensions: ');
  Element('e11', A[1, 1]);
  WriteLn;
end;

procedure Attempt(const Title: string; const F: TFunc<Variant>);
var
  R: Variant;
begin
  Write('  ', Title, ': ');
  try
    R := F();
    Write(VarTypeAsText(VarType(R)), ' clear=', VarIsClear(R));
  except
    on X: Exception do Write(X.ClassName, ': ', X.Message);
  end;
  WriteLn;
end;

procedure Ofs(const Title: string; const Values: array of Variant);
var
  A: Variant;
  I: Integer;
begin
  Write(Title, ': ');
  A := VarArrayOf(Values);
  Write(VarTypeAsText(VarType(A)), ' [', VarArrayLowBound(A, 1), '..', VarArrayHighBound(A, 1), ']');
  for I := VarArrayLowBound(A, 1) to VarArrayHighBound(A, 1) do
    Write(' ', VarTypeAsText(VarType(A[I])));
  WriteLn;
end;

var
  K: Integer;
  UA, DA, EA, IA, VA: Variant;
  Back: IInterface;
begin
  for K := 0 to $1F do
    Kind(K);
  for K := $FE to $103 do
    Kind(K);
  Kind($FFF);
  Kind($1000);
  Kind($2003);
  Kind($200C);
  Kind($4003);
  Kind($400D);
  Kind($8003);
  Kind($FFFF);
  Kind($1000C);

  Bounds('none', [], varInteger);
  Bounds('odd', [0, 1, 2], varUnknown);
  Bounds('no elements', [0, -1], varError);
  Bounds('below', [0, -2], varDispatch);
  Bounds('5..4', [5, 4], varUnknown);
  Bounds('-5..-3', [-5, -3], varError);
  Bounds('highest', [MaxInt - 1, MaxInt], varDispatch);
  Bounds('lowest', [-MaxInt - 1, -MaxInt], varError);
  Bounds('two dimensions', [0, 1, 3, 4], varUnknown);
  Bounds('strings', [0, 1, 3, 4], varString);
  Bounds('no unicode strings', [0, -1], varUString);
  Dims(8, varError);
  Dims(64, varInteger);
  Dims(65, varInteger);
  Dims(65, varUnknown);
  Dims(100, varVariant);

  Stores(varUnknown);
  Stores(varDispatch);
  Stores(varError);
  Stores(varOleStr);

  UA := VarArrayCreate([0, 1], varUnknown);
  DA := VarArrayCreate([0, 1], varDispatch);
  EA := VarArrayCreate([0, 1], varError);
  IA := VarArrayCreate([0, 1], varInteger);
  VA := VarArrayCreate([0, 1], varVariant);
  WriteLn('across kinds');
  Put('nil dispatch into unknowns', UA, DA[1]);
  Put('error into unknowns', UA, EA[1]);
  Put('nil unknown into dispatches', DA, UA[1]);
  Put('error into dispatches', DA, EA[1]);
  Put('nil unknown into errors', EA, UA[1]);
  Put('nil dispatch into errors', EA, DA[1]);
  Put('error into errors', EA, EA[1]);
  Put('nil unknown into integers', IA, UA[1]);
  Put('nil dispatch into integers', IA, DA[1]);
  Put('error into integers', IA, EA[1]);
  Put('nil unknown into variants', VA, UA[1]);
  Put('nil dispatch into variants', VA, DA[1]);
  Put('error into variants', VA, EA[1]);

  WriteLn('elements read and converted');
  try
    Back := DA[1];
    WriteLn('  dispatch as IInterface: nil=', Back = nil);
  except
    on X: Exception do WriteLn('  dispatch as IInterface: ', X.ClassName, ': ', X.Message);
  end;
  try
    Back := UA[1];
    WriteLn('  unknown as IInterface: nil=', Back = nil);
  except
    on X: Exception do WriteLn('  unknown as IInterface: ', X.ClassName, ': ', X.Message);
  end;
  try
    Back := EA[1];
    WriteLn('  error as IInterface: nil=', Back = nil);
  except
    on X: Exception do WriteLn('  error as IInterface: ', X.ClassName, ': ', X.Message);
  end;
  try
    WriteLn('  error as Double: ', Double(EA[1]));
  except
    on X: Exception do WriteLn('  error as Double: ', X.ClassName, ': ', X.Message);
  end;
  try
    WriteLn('  error as Boolean: ', Boolean(EA[1]));
  except
    on X: Exception do WriteLn('  error as Boolean: ', X.ClassName, ': ', X.Message);
  end;
  try
    WriteLn('  dispatch as Boolean: ', Boolean(DA[1]));
  except
    on X: Exception do WriteLn('  dispatch as Boolean: ', X.ClassName, ': ', X.Message);
  end;
  try
    WriteLn('  error written: ', EA[1]);
  except
    on X: Exception do WriteLn('  error written: ', X.ClassName, ': ', X.Message);
  end;
  try
    WriteLn('  error in Format: ', Format('%s', [EA[1]]));
  except
    on X: Exception do WriteLn('  error in Format: ', X.ClassName, ': ', X.Message);
  end;
  Attempt('error + 1', function: Variant begin Result := EA[1] + 1; end);
  Attempt('unknown + 1', function: Variant begin Result := UA[1] + 1; end);
  Attempt('dispatch * 2', function: Variant begin Result := DA[1] * 2; end);
  Attempt('error + text', function: Variant begin Result := EA[1] + 'x'; end);
  Attempt('error and True', function: Variant begin Result := EA[1] and True; end);
  Attempt('unknown as Unknown', function: Variant begin Result := VarAsType(UA[1], varUnknown); end);
  Attempt('dispatch as Unknown', function: Variant begin Result := VarAsType(DA[1], varUnknown); end);
  Attempt('error as Unknown', function: Variant begin Result := VarAsType(EA[1], varUnknown); end);
  Attempt('Empty as Dispatch', function: Variant begin Result := VarAsType(Unassigned, varDispatch); end);
  Attempt('unknown as Dispatch', function: Variant begin Result := VarAsType(UA[1], varDispatch); end);
  Attempt('Empty as Error', function: Variant begin Result := VarAsType(Unassigned, varError); end);
  Attempt('error as Error', function: Variant begin Result := VarAsType(EA[1], varError); end);
  Attempt('5 as Error', function: Variant begin Result := VarAsType(5, varError); end);
  Attempt('error as OleStr', function: Variant begin Result := VarAsType(EA[1], varOleStr); end);
  WriteLn('  error: numeric ', VarIsNumeric(EA[1]), ' ordinal ', VarIsOrdinal(EA[1]), ' float ', VarIsFloat(EA[1]), ' str ',
    VarIsStr(EA[1]), ' null ', VarIsNull(EA[1]), ' array ', VarIsArray(EA[1]), ' dims ', VarArrayDimCount(EA[1]),
    ' type ', VarIsType(EA[1], varError));

  Ofs('of none', []);
  Ofs('of mixed', [1, 'a', 2.5, True, Null, Unassigned, 3000000000]);
  Ofs('of elements', [UA[0], DA[0], EA[0], UA]);
end.

(* Output:
kind $0000: EVariantArrayCreateError: Error creating variant or safe array
kind $0001: EVariantArrayCreateError: Error creating variant or safe array
kind $0002: Array Smallint $2002 [0..1] e0=Smallint empty=FALSE clear=FALSE text="0" int=0
kind $0003: Array Integer $2003 [0..1] e0=Integer empty=FALSE clear=FALSE text="0" int=0
kind $0004: Array Single $2004 [0..1] e0=Single empty=FALSE clear=FALSE text="0" int=0
kind $0005: Array Double $2005 [0..1] e0=Double empty=FALSE clear=FALSE text="0" int=0
kind $0006: Array Currency $2006 [0..1] e0=Currency empty=FALSE clear=FALSE text="0" int=0
kind $0007: Array Date $2007 [0..1] e0=Date empty=FALSE clear=FALSE text="12:00:00 AM" int=0
kind $0008: Array OleStr $2008 [0..1] e0=OleStr empty=FALSE clear=FALSE text="" int= int EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
kind $0009: Array Dispatch $2009 [0..1] e0=Dispatch empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
kind $000A: Array Error $200A [0..1] e0=Error empty=FALSE clear=FALSE text=" text EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Error) into type (Integer)
kind $000B: Array Boolean $200B [0..1] e0=Boolean empty=FALSE clear=FALSE text="False" int=0
kind $000C: Array Variant $200C [0..1] e0=Empty empty=TRUE clear=TRUE text="" int=0
kind $000D: Array Unknown $200D [0..1] e0=Unknown empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Integer)
kind $000E: EVariantArrayCreateError: Error creating variant or safe array
kind $000F: EVariantArrayCreateError: Error creating variant or safe array
kind $0010: Array ShortInt $2010 [0..1] e0=ShortInt empty=FALSE clear=FALSE text="0" int=0
kind $0011: Array Byte $2011 [0..1] e0=Byte empty=FALSE clear=FALSE text="0" int=0
kind $0012: Array Word $2012 [0..1] e0=Word empty=FALSE clear=FALSE text="0" int=0
kind $0013: Array Cardinal $2013 [0..1] e0=Cardinal empty=FALSE clear=FALSE text="0" int=0
kind $0014: Array Int64 $2014 [0..1] e0=Int64 empty=FALSE clear=FALSE text="0" int=0
kind $0015: Array UInt64 $2015 [0..1] e0=UInt64 empty=FALSE clear=FALSE text="0" int=0
kind $0016: EVariantArrayCreateError: Error creating variant or safe array
kind $0017: EVariantArrayCreateError: Error creating variant or safe array
kind $0018: EVariantArrayCreateError: Error creating variant or safe array
kind $0019: EVariantArrayCreateError: Error creating variant or safe array
kind $001A: EVariantArrayCreateError: Error creating variant or safe array
kind $001B: EVariantArrayCreateError: Error creating variant or safe array
kind $001C: EVariantArrayCreateError: Error creating variant or safe array
kind $001D: EVariantArrayCreateError: Error creating variant or safe array
kind $001E: EVariantArrayCreateError: Error creating variant or safe array
kind $001F: EVariantArrayCreateError: Error creating variant or safe array
kind $00FE: EVariantArrayCreateError: Error creating variant or safe array
kind $00FF: EVariantArrayCreateError: Error creating variant or safe array
kind $0100: EVariantArrayCreateError: Error creating variant or safe array
kind $0101: EVariantArrayCreateError: Error creating variant or safe array
kind $0102: EVariantArrayCreateError: Error creating variant or safe array
kind $0103: EVariantArrayCreateError: Error creating variant or safe array
kind $0FFF: EVariantArrayCreateError: Error creating variant or safe array
kind $1000: EVariantArrayCreateError: Error creating variant or safe array
kind $2003: EVariantArrayCreateError: Error creating variant or safe array
kind $200C: EVariantArrayCreateError: Error creating variant or safe array
kind $4003: EVariantArrayCreateError: Error creating variant or safe array
kind $400D: EVariantArrayCreateError: Error creating variant or safe array
kind $8003: EVariantArrayCreateError: Error creating variant or safe array
kind $FFFF: EVariantArrayCreateError: Error creating variant or safe array
kind $1000C: Array Variant $200C [0..1] e0=Empty empty=TRUE clear=TRUE text="" int=0
none: EVariantArrayCreateError: Error creating variant or safe array
odd: EVariantArrayCreateError: Error creating variant or safe array
no elements: Array Error dims=1 [0..-1]
below: EVariantArrayCreateError: Error creating variant or safe array
5..4: Array Unknown dims=1 [5..4]
-5..-3: Array Error dims=1 [-5..-3]
highest: Array Dispatch dims=1 [2147483646..2147483647]
lowest: Array Error dims=1 [-2147483648..-2147483647]
two dimensions: Array Unknown dims=2 [0..1] [3..4]
strings: EVariantArrayCreateError: Error creating variant or safe array
no unicode strings: EVariantArrayCreateError: Error creating variant or safe array
8 dims of Error: Array Error dims=8 [0..0] [0..0] [0..0]
64 dims of Integer: Array Integer dims=64 [0..0] [0..0] [0..0]
65 dims of Integer: EVariantArrayCreateError: Error creating variant or safe array
65 dims of Unknown: EVariantArrayCreateError: Error creating variant or safe array
100 dims of Variant: EVariantArrayCreateError: Error creating variant or safe array
stores into an array of Unknown
  put unassigned (Empty): ok Unknown clear=TRUE
  put null (Null): EVariantTypeCastError: Could not convert variant of type (Null) into type (Unknown)
  put int (Byte): EVariantTypeCastError: Could not convert variant of type (Byte) into type (Unknown)
  put str (UnicodeString): EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Unknown)
  put double (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Unknown)
  put curr (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Unknown)
  put true (Boolean): EVariantTypeCastError: Could not convert variant of type (Boolean) into type (Unknown)
  put element (Unknown): ok Unknown clear=TRUE
  put intf (Unknown): ok Unknown clear=FALSE
  redim to 4: e4=Unknown empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Integer)
  two dimensions: e11=Unknown empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Integer)
stores into an array of Dispatch
  put unassigned (Empty): ok Dispatch clear=TRUE
  put null (Null): EVariantTypeCastError: Could not convert variant of type (Null) into type (Dispatch)
  put int (Byte): EVariantTypeCastError: Could not convert variant of type (Byte) into type (Dispatch)
  put str (UnicodeString): EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Dispatch)
  put double (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Dispatch)
  put curr (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Dispatch)
  put true (Boolean): EVariantTypeCastError: Could not convert variant of type (Boolean) into type (Dispatch)
  put element (Dispatch): ok Dispatch clear=TRUE
  put intf (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
  redim to 4: e4=Dispatch empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
  two dimensions: e11=Dispatch empty=FALSE clear=TRUE text=" text EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
stores into an array of Error
  put unassigned (Empty): EVariantTypeCastError: Could not convert variant of type (Empty) into type (Error)
  put null (Null): EVariantTypeCastError: Could not convert variant of type (Null) into type (Error)
  put int (Byte): EVariantTypeCastError: Could not convert variant of type (Byte) into type (Error)
  put str (UnicodeString): EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Error)
  put double (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Error)
  put curr (Currency): EVariantTypeCastError: Could not convert variant of type (Currency) into type (Error)
  put true (Boolean): EVariantTypeCastError: Could not convert variant of type (Boolean) into type (Error)
  put element (Error): ok Error clear=FALSE
  put intf (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Error)
  redim to 4: e4=Error empty=FALSE clear=FALSE text=" text EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Error) into type (Integer)
  two dimensions: e11=Error empty=FALSE clear=FALSE text=" text EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr) int= int EVariantTypeCastError: Could not convert variant of type (Error) into type (Integer)
stores into an array of OleStr
  put unassigned (Empty): ok OleStr clear=FALSE
  put null (Null): EVariantTypeCastError: Could not convert variant of type (Null) into type (OleStr)
  put int (Byte): ok OleStr clear=FALSE
  put str (UnicodeString): ok OleStr clear=FALSE
  put double (Currency): ok OleStr clear=FALSE
  put curr (Currency): ok OleStr clear=FALSE
  put true (Boolean): ok OleStr clear=FALSE
  put element (OleStr): ok OleStr clear=FALSE
  put intf (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
  redim to 4: e4=OleStr empty=FALSE clear=FALSE text="" int= int EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
  two dimensions: e11=OleStr empty=FALSE clear=FALSE text="" int= int EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
across kinds
  put nil dispatch into unknowns (Dispatch): ok Unknown clear=TRUE
  put error into unknowns (Error): EVariantTypeCastError: Could not convert variant of type (Error) into type (Unknown)
  put nil unknown into dispatches (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
  put error into dispatches (Error): EVariantTypeCastError: Could not convert variant of type (Error) into type (Dispatch)
  put nil unknown into errors (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Error)
  put nil dispatch into errors (Dispatch): EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Error)
  put error into errors (Error): ok Error clear=FALSE
  put nil unknown into integers (Unknown): EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Integer)
  put nil dispatch into integers (Dispatch): EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
  put error into integers (Error): EVariantTypeCastError: Could not convert variant of type (Error) into type (Integer)
  put nil unknown into variants (Unknown): ok Unknown clear=TRUE
  put nil dispatch into variants (Dispatch): ok Dispatch clear=TRUE
  put error into variants (Error): ok Error clear=FALSE
elements read and converted
  dispatch as IInterface: nil=TRUE
  unknown as IInterface: nil=TRUE
  error as IInterface: EVariantTypeCastError: Could not convert variant of type (Error) into type (Unknown)
  error as Double:   error as Double: EVariantTypeCastError: Could not convert variant of type (Error) into type (Double)
  error as Boolean:   error as Boolean: EVariantTypeCastError: Could not convert variant of type (Error) into type (Boolean)
  dispatch as Boolean:   dispatch as Boolean: EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Boolean)
  error written:   error written: EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr)
  error in Format:   error in Format: EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr)
  error + 1: EVariantInvalidOpError: Invalid variant operation
  unknown + 1: EVariantInvalidOpError: Invalid variant operation
  dispatch * 2: EVariantInvalidOpError: Invalid variant operation
  error + text: EVariantInvalidOpError: Invalid variant operation
  error and True: EVariantInvalidOpError: Invalid variant operation
  unknown as Unknown: Unknown clear=TRUE
  dispatch as Unknown: Unknown clear=TRUE
  error as Unknown: EVariantTypeCastError: Could not convert variant of type (Error) into type (Unknown)
  Empty as Dispatch: Dispatch clear=TRUE
  unknown as Dispatch: EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
  Empty as Error: EVariantTypeCastError: Could not convert variant of type (Empty) into type (Error)
  error as Error: Error clear=FALSE
  5 as Error: EVariantTypeCastError: Could not convert variant of type (Byte) into type (Error)
  error as OleStr: EVariantTypeCastError: Could not convert variant of type (Error) into type (OleStr)
  error: numeric FALSE ordinal FALSE float FALSE str FALSE null FALSE array FALSE dims 0 type TRUE
of none: Array Variant [0..-1]
of mixed: Array Variant [0..6] Byte OleStr Currency Boolean Null Empty Cardinal
of elements: Array Variant [0..3] Unknown Dispatch Error Array Unknown
*)
