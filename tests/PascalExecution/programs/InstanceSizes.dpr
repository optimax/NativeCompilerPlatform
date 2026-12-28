program InstanceSizes;
{ TObject.InstanceSize (TO-DO-PAS "Native Pascal: TObject.InstanceSize"), the bytes the platform allocates for an object
  of the class (TO-DO-PAS "Native Pascal: Classes Laid Out by the Platform's Rules"): how much a class's objects take
  beyond its ancestor's or another class's, a packed class's, a class's under the A switch 2, one holding a string, and
  whether an object's size covers its last field; called on a class, a class reference, an object, and bare in a class
  method and a method. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TOne = class
    A: Byte;
  end;
  TTwo = class(TOne)
    B: Byte;
    C: Int64;
  end;
  TThree = class(TTwo)
    D: Word;
    class function Twice: Integer;
    function Own: Integer;
  end;
  TPackedOne = packed class
    A: Byte;
    B: Word;
  end;
  TPackedSub = packed class(TOne)
    B: Byte;
    C: Int64;
  end;
{$A2}
  TA2 = class
    A: Byte;
    B: Int64;
  end;
{$A8}
  TStrings3 = class
    S: string;
    T: string;
    U: Byte;
  end;
  TEmpty = class
  end;

class function TThree.Twice: Integer;
begin
  Result := 2 * InstanceSize;
end;

function TThree.Own: Integer;
begin
  Result := InstanceSize;
end;

function Covers(O: TObject; Last: Pointer; Size: Integer): Boolean;
begin
  Result := NativeInt(Last) + Size - NativeInt(Pointer(O)) <= O.InstanceSize;
end;

var
  C: TClass;
  O: TObject;
  T: TThree;
  P: TPackedSub;
  A: TA2;
  S: TStrings3;
begin
  WriteLn('beyond TObject: ', TOne.InstanceSize - TObject.InstanceSize, ' ', TTwo.InstanceSize - TObject.InstanceSize, ' ',
    TThree.InstanceSize - TObject.InstanceSize, ' ', TEmpty.InstanceSize - TObject.InstanceSize);
  WriteLn('beyond the ancestor: ', TTwo.InstanceSize - TOne.InstanceSize, ' ', TThree.InstanceSize - TTwo.InstanceSize, ' ',
    TPackedSub.InstanceSize - TOne.InstanceSize);
  WriteLn('packed: ', TPackedOne.InstanceSize - TObject.InstanceSize, ' ', TPackedSub.InstanceSize - TObject.InstanceSize);
  WriteLn('A2: ', TA2.InstanceSize - TObject.InstanceSize);
  WriteLn('strings: ', TStrings3.InstanceSize - TObject.InstanceSize);
  C := TThree;
  WriteLn('class reference: ', C.InstanceSize = TThree.InstanceSize, ' ', C.InstanceSize > TTwo.InstanceSize);
  O := TTwo.Create;
  WriteLn('object: ', O.InstanceSize = TTwo.InstanceSize, ' ', O.InstanceSize >= TOne.InstanceSize);
  O.Free;
  T := TThree.Create;
  WriteLn('methods: ', TThree.Twice = 2 * TThree.InstanceSize, ' ', T.Own = TThree.InstanceSize);
  WriteLn('covers: ', Covers(T, @T.D, SizeOf(T.D)), ' ', Covers(T, @T.C, SizeOf(T.C)));
  P := TPackedSub.Create;
  A := TA2.Create;
  S := TStrings3.Create;
  WriteLn('covers more: ', Covers(P, @P.C, SizeOf(P.C)), ' ', Covers(A, @A.B, SizeOf(A.B)), ' ', Covers(S, @S.U, SizeOf(S.U)));
  T.Free;
  P.Free;
  A.Free;
  S.Free;
end.

{ The sizes below are the platform's, not dcc64 37.0's: a descendant's first field right after its ancestor's last, not
  rounded up to 8, and packed and the A switch not followed. dcc64's differences were: beyond TObject: 8 24 32 0; beyond
  the ancestor: 16 8 16; packed: 8 24 (A2 and strings as below). }

(* Output:
beyond TObject: 8 16 24 0
beyond the ancestor: 8 8 8
packed: 8 16
A2: 16
strings: 24
class reference: TRUE TRUE
object: TRUE TRUE
methods: TRUE TRUE
covers: TRUE TRUE
covers more: TRUE TRUE TRUE
*)
