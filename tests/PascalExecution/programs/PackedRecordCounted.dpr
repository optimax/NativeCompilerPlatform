program PackedRecordCounted;
{ Counted fields of packed records and of records under the A switch 2 and 4, which Delphi places at offsets that are no
  multiple of 8 (TO-DO-PAS "Native Pascal: An Interface in a Packed Record's Region"): an interface, a COM interface, a
  variant holding an interface, a method reference capturing one, a string, a dynamic array of interfaces and a method
  pointer, beside a Byte before and a Word after; a packed record holding a record that holds an interface; each counted
  and released as dcc64 37.0's are, where the record goes out of scope, is assigned over, copied, given by value and by
  var, held by a static array, a dynamic array, an object and a global. The fields' values are printed, and each object
  prints its number when it is destroyed. Native Pascal holds each such field at the next multiple of 8, so the sizes and
  the later fields' offsets are not printed (the Language Reference's section 16). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TNotifyEvent = procedure(Sender: TObject) of object;
  TProc = reference to procedure;

  ICom = interface(IUnknown)
    ['{6A3C2B10-1111-4222-8333-944455556621}']
    function Get: Integer; stdcall;
  end;

  TCounter = class(TInterfacedObject, ICom)
    N: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function Get: Integer; stdcall;
    procedure Notify(Sender: TObject);
  end;

  TIntf = packed record
    B: Byte;
    I: IInterface;
    W: Word;
  end;
  TCom = packed record
    B: Byte;
    C: ICom;
    W: Word;
  end;
  TVar = packed record
    B: Byte;
    V: Variant;
    W: Word;
  end;
  TRef = packed record
    B: Byte;
    R: TProc;
    W: Word;
  end;
  TStr = packed record
    B: Byte;
    S: string;
    W: Word;
  end;
  TDyn = packed record
    B: Byte;
    D: array of IInterface;
    W: Word;
  end;
  TMeth = packed record
    B: Byte;
    M: TNotifyEvent;
    W: Word;
  end;
  TInner = record
    I: IInterface;
  end;
  TOuter = packed record
    B: Byte;
    Inner: TInner;
    W: Word;
  end;
{$A2}
  TIntf2 = record
    B: Byte;
    I: IInterface;
    W: Word;
  end;
{$A4}
  TIntf4 = record
    B: Byte;
    I: IInterface;
    L: Int64;
  end;
{$A8}

  THolder = class
    R: TIntf;
  end;

constructor TCounter.Create(AN: Integer);
begin
  N := AN;
end;

destructor TCounter.Destroy;
begin
  WriteLn('destroyed ', N);
  inherited;
end;

function TCounter.Get: Integer;
begin
  Result := N;
end;

procedure TCounter.Notify(Sender: TObject);
begin
  WriteLn('notified ', N);
end;

procedure RunIntf;
var
  R: TIntf;
begin
  R.B := 1;
  R.I := TCounter.Create(1);
  R.W := 2;
  WriteLn('intf ', R.B, ' ', R.W, ' ', R.I <> nil);
end;

procedure RunAssigned;
var
  R: TIntf;
begin
  R.I := TCounter.Create(2);
  R.I := TCounter.Create(3);
  WriteLn('assigned over');
  R.I := nil;
  WriteLn('cleared');
end;

procedure RunCom;
var
  R: TCom;
begin
  R.B := 1;
  R.C := TCounter.Create(4);
  R.W := 2;
  WriteLn('com ', R.B, ' ', R.W, ' ', R.C.Get);
end;

procedure RunVar;
var
  R: TVar;
  I: IInterface;
begin
  R.B := 1;
  I := TCounter.Create(5);
  R.V := I;
  I := nil;
  R.W := 2;
  WriteLn('variant ', R.B, ' ', R.W);
end;

procedure RunRef;
var
  R: TRef;
  C: IInterface;
begin
  C := TCounter.Create(6);
  R.B := 1;
  R.R := procedure begin WriteLn('reference called ', C <> nil) end;
  C := nil;
  R.W := 2;
  R.R();
  WriteLn('reference ', R.B, ' ', R.W);
end;

procedure RunStr;
var
  R, Q: TStr;
begin
  R.B := 1;
  R.S := 'abc';
  R.W := 2;
  Q := R;
  R.S := R.S + 'def';
  WriteLn('string ', R.B, ' ', R.S, ' ', Q.S, ' ', R.W);
end;

procedure RunDyn;
var
  R: TDyn;
begin
  R.B := 1;
  SetLength(R.D, 2);
  R.D[0] := TCounter.Create(7);
  R.D[1] := TCounter.Create(8);
  R.W := 2;
  WriteLn('dynamic array ', R.B, ' ', Length(R.D), ' ', R.W);
end;

procedure RunMeth;
var
  R: TMeth;
  C: TCounter;
begin
  C := TCounter.Create(9);
  R.B := 1;
  R.M := C.Notify;
  R.W := 2;
  R.M(nil);
  WriteLn('method pointer ', R.B, ' ', R.W, ' ', Assigned(R.M));
  C.Free;
end;

procedure RunOuter;
var
  R: TOuter;
begin
  R.B := 1;
  R.Inner.I := TCounter.Create(10);
  R.W := 2;
  WriteLn('nested ', R.B, ' ', R.W);
end;

procedure RunAligned;
var
  R2: TIntf2;
  R4: TIntf4;
begin
  R2.B := 1;
  R2.I := TCounter.Create(11);
  R2.W := 2;
  R4.B := 3;
  R4.I := TCounter.Create(12);
  R4.L := 4000000000;
  WriteLn('aligned ', R2.B, ' ', R2.W, ' ', R4.B, ' ', R4.L);
  R2.I := nil;
  WriteLn('aligned cleared');
end;

procedure RunCopy;
var
  R, Q: TIntf;
begin
  R.I := TCounter.Create(13);
  Q := R;
  R.I := nil;
  WriteLn('copy kept');
  Q.I := nil;
  WriteLn('copy cleared');
end;

procedure TakeValue(R: TIntf);
begin
  WriteLn('by value ', R.B, ' ', R.I <> nil);
end;

procedure TakeVar(var R: TIntf);
begin
  R.I := TCounter.Create(15);
  R.B := 5;
end;

procedure RunParameters;
var
  R: TIntf;
begin
  R.B := 4;
  R.I := TCounter.Create(14);
  TakeValue(R);
  TakeVar(R);
  WriteLn('by var ', R.B);
end;

procedure RunArrays;
var
  A: array[0..1] of TIntf;
  D: array of TIntf;
begin
  A[0].I := TCounter.Create(16);
  A[1].I := TCounter.Create(17);
  SetLength(D, 2);
  D[0].I := TCounter.Create(18);
  D[1].B := 6;
  D[1].I := TCounter.Create(19);
  WriteLn('arrays ', D[1].B);
  A[0].I := nil;
  WriteLn('element cleared');
  SetLength(D, 1);
  WriteLn('shortened');
  D := nil;
  WriteLn('emptied');
end;

procedure RunObject;
var
  H: THolder;
begin
  H := THolder.Create;
  H.R.B := 7;
  H.R.I := TCounter.Create(20);
  WriteLn('object ', H.R.B);
  H.Free;
  WriteLn('object freed');
end;

var
  G: TIntf;

begin
  RunIntf;
  RunAssigned;
  RunCom;
  RunVar;
  RunRef;
  RunStr;
  RunDyn;
  RunMeth;
  RunOuter;
  RunAligned;
  RunCopy;
  RunParameters;
  RunArrays;
  RunObject;
  G.I := TCounter.Create(21);
  WriteLn('end');
end.

(* Output:
intf 1 2 TRUE
destroyed 1
destroyed 2
assigned over
destroyed 3
cleared
com 1 2 4
destroyed 4
variant 1 2
destroyed 5
destroyed 6
reference called FALSE
reference 1 2
string 1 abcdef abc 2
dynamic array 1 2 2
destroyed 7
destroyed 8
notified 9
method pointer 1 2 TRUE
destroyed 9
nested 1 2
destroyed 10
aligned 1 2 3 4000000000
destroyed 11
aligned cleared
destroyed 12
copy kept
destroyed 13
copy cleared
by value 4 TRUE
destroyed 14
by var 5
destroyed 15
arrays 6
destroyed 16
element cleared
destroyed 19
shortened
destroyed 18
emptied
destroyed 17
object 7
destroyed 20
object freed
end
destroyed 21
*)
