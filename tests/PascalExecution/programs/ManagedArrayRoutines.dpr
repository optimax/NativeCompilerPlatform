program ManagedArrayRoutines;
{ CopyArray, InitializeArray, FinalizeArray and MoveChars (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as
  dcc64 37.0's program runs them: elements of a string, an AnsiString (its code page kept), a WideString, an interface
  (counted), a dynamic array and a variant assigned from an array to another, made empty without being finalized, and
  finalized; nothing for a count of 0 or below; EInvalidPointer for a type that is not managed, and for Mark and
  Release. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TCounted = class(TInterfacedObject)
  public
    destructor Destroy; override;
  end;

destructor TCounted.Destroy;
begin
  WriteLn('  destroyed');
  inherited;
end;

var
  SA, SB: array[0..2] of string;
  AA, AB: array[0..1] of RawByteString;
  R: RawByteString;
  WA, WB: array[0..1] of WideString;
  IA, IB: array[0..1] of IInterface;
  DA, DB: array[0..1] of TArray<Integer>;
  VA, VB: array[0..1] of Variant;
  NA, NB: array[0..1] of Integer;
  Counted: TCounted;
  Raw: array[0..1] of NativeInt;
  Chars: array[0..7] of Char;
  S: string;

procedure Attempt(Step: Integer);
begin
  try
    case Step of
      0: CopyArray(@NB, @NA, TypeInfo(Integer), 2);
      1: InitializeArray(@NA, TypeInfo(Integer), 2);
      2: FinalizeArray(@NA, TypeInfo(Double), 1);
      3: CopyArray(@NB, @NA, TypeInfo(Integer), 0);
      4: CopyArray(@NB, @NA, TypeInfo(Integer), -1);
      5: InitializeArray(@NA, TypeInfo(Integer), 0);
      6: FinalizeArray(@NA, TypeInfo(Integer), 0);
      7: Mark;
      8: Release;
    end;
    WriteLn(Step, ' done');
  except
    on E: Exception do
      WriteLn(Step, ' ', E.ClassName, ' ', E.Message);
  end;
end;

var
  I: Integer;

begin
  SA[0] := 'x';
  SA[1] := 'y' + IntToStr(5);
  SA[2] := 'z';
  CopyArray(@SB, @SA, TypeInfo(string), 2);
  SA[1] := 'changed';
  WriteLn('string copy ', SB[0], ' ', SB[1], ' [', SB[2], ']');
  FinalizeArray(@SB, TypeInfo(string), 3);
  WriteLn('string finalized [', SB[0], '] [', SB[1], '] [', SB[2], '] ', Length(SB[0]));
  R := 'ab';
  SetCodePage(R, 1251, False);
  AA[0] := R;
  AA[1] := 'cd';
  CopyArray(@AB, @AA, TypeInfo(RawByteString), 2);
  WriteLn('AnsiString copy ', AB[0], ' ', StringCodePage(AB[0]), ' ', AB[1]);
  FinalizeArray(@AB, TypeInfo(AnsiString), 2);
  WriteLn('AnsiString finalized [', AB[0], '] [', AB[1], ']');
  WA[0] := 'w0';
  WA[1] := 'w1';
  CopyArray(@WB, @WA, TypeInfo(WideString), 2);
  WriteLn('WideString copy ', WB[0], ' ', WB[1]);
  FinalizeArray(@WB, TypeInfo(WideString), 2);
  WriteLn('WideString finalized [', WB[0], '] [', WB[1], ']');
  Counted := TCounted.Create;
  IA[0] := Counted;
  CopyArray(@IB, @IA, TypeInfo(IInterface), 2);
  WriteLn('interface copy ', Counted.RefCount, ' ', IB[1] = nil);
  IA[0] := nil;
  WriteLn('interface released ', Counted.RefCount);
  FinalizeArray(@IB, TypeInfo(IInterface), 2);
  WriteLn('interface finalized ', IB[0] = nil);
  DA[0] := [1, 2];
  DA[1] := [3];
  CopyArray(@DB, @DA, TypeInfo(TArray<Integer>), 2);
  DA[0][0] := 99;
  WriteLn('dynamic array copy ', DB[0][0], ' ', Length(DB[0]), ' ', Length(DB[1]));
  FinalizeArray(@DB, TypeInfo(TArray<Integer>), 2);
  WriteLn('dynamic array finalized ', Length(DB[0]), ' ', Length(DB[1]));
  VA[0] := 42;
  VA[1] := 'text';
  CopyArray(@VB, @VA, TypeInfo(Variant), 2);
  VA[1] := 'other';
  WriteLn('variant copy ', Integer(VB[0]), ' ', string(VB[1]));
  FinalizeArray(@VB, TypeInfo(Variant), 2);
  WriteLn('variant finalized ', TVarData(VB[0]).VType, ' ', TVarData(VB[1]).VType);
  Raw[0] := 12345;
  Raw[1] := 678;
  InitializeArray(@Raw, TypeInfo(string), 2);
  WriteLn('initialized ', Raw[0], ' ', Raw[1]);
  NA[0] := 1;
  NA[1] := 2;
  for I := 0 to 8 do
    Attempt(I);
  S := 'abcdef';
  FillChar(Chars, SizeOf(Chars), 0);
  MoveChars(S[2], Chars[1], 3);
  MoveChars(S[1], Chars[0], 0);
  MoveChars(S[1], Chars[0], -1);
  WriteLn('MoveChars ', Ord(Chars[0]), ' ', Chars[1], Chars[2], Chars[3], ' ', Ord(Chars[4]));
end.

(* Output:
string copy x y5 []
string finalized [] [] [] 0
AnsiString copy ab 1251 cd
AnsiString finalized [] []
WideString copy w0 w1
WideString finalized [] []
interface copy 2 TRUE
interface released 1
  destroyed
interface finalized TRUE
dynamic array copy 99 2 1
dynamic array finalized 0 0
variant copy 42 text
variant finalized 0 0
initialized 0 0
0 EInvalidPointer Invalid pointer operation
1 EInvalidPointer Invalid pointer operation
2 EInvalidPointer Invalid pointer operation
3 done
4 done
5 done
6 done
7 EInvalidPointer Invalid pointer operation
8 EInvalidPointer Invalid pointer operation
MoveChars 0 bcd 0
*)
