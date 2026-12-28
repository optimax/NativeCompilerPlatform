program InsertTypeNames;

{ Insert's E2010 naming its two types as dcc64 37.0 names them: a list of reals or of a string beside integers 'Literal
  list'; a real constant 'Double', a real variable by its type; a static array of no name 'array[L..H] of' its element,
  its bounds ordinals (an enumeration's, a Char's, a Boolean's), a dimension after another as an array's element; a
  dynamic array of no name of NativeInt or NativeUInt 'array of Int64' and 'array of UInt64', a named one by its name; a
  NativeInt value 'Int64', a PChar 'PWideChar'; two types of one name E2008 (two arrays of Integer declared apart, an
  array of NativeInt and one of Int64, an array[-3..-2] of Integer, named 'array of Integer'). (TO-DO-PAS "Native
  Pascal: Insert's E2010 for a Real List and a Static Array", its probes.) }

{$APPTYPE CONSOLE}

type
  TNI = array of NativeInt;
  TE = (e1, e2, e3);
  TRec = record A: Integer; end;

var
  D: array of Integer; D2: array of Integer; DN: TNI; DA: array of NativeInt; D64: array of Int64; DU: array of NativeUInt;
  SA: array[0..1] of Integer; SM: array[0..1, 0..2] of Integer; SC: array['a'..'c'] of Integer;
  SBo: array[Boolean] of Integer; SN: array[-1..1] of Integer; SE: array[TE] of Integer; SE2: array[e2..e3] of Integer;
  SR: array[0..1] of TRec; SNeg: array[-3..-2] of Integer; SW: array[Word] of Byte; DSA: array of array[0..1] of Integer;
  DS: array of string; X: Double; C: Currency; NI: NativeInt; P: PChar; DT: TArray<Integer>;

procedure Lists;
begin
  Insert([1.5], D, 0);
  Insert([1, 'a'], DN, 0);
  Insert([1, 'a'], DA, 0);
  Insert([1.5], DS, 0);
end;

procedure Reals;
begin
  Insert(1.5, D, 0);
  Insert(1.5 * 2, DU, 0);
  Insert(X, D, 0);
  Insert(C, D, 0);
end;

procedure StaticArrays;
begin
  Insert(SA, D, 0);
  Insert(SM, D, 0);
  Insert(SC, D, 0);
  Insert(SBo, D, 0);
  Insert(SN, D, 0);
  Insert(SE, D, 0);
  Insert(SE2, D, 0);
  Insert(SR, D, 0);
  Insert(SW, D, 0);
  Insert(SA, DA, 0);
  Insert(SA, DT, 0);
  Insert(SA, DSA, 0);
end;

procedure DynamicArrays;
begin
  Insert(DA, D, 0);
  Insert(DU, D, 0);
  Insert(DN, D, 0);
  Insert(NI, DS, 0);
  Insert(P, D, 0);
  Insert(D, DT, 0);
end;

procedure OneName;
begin
  Insert(D2, D, 0);
  Insert(D64, DA, 0);
  Insert(SNeg, D, 0);
end;

begin
  Lists;
  Reals;
  StaticArrays;
  DynamicArrays;
  OneName;
end.
