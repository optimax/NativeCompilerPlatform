program ArrayConcatRefs;
{ + of dynamic arrays whose elements are a class, a class reference, a procedural type, a method pointer or an interface
  (TO-DO-PAS "Native Pascal: + of Dynamic Arrays of Classes and Procedural Types"): a bracketed list on either side, two
  arrays, an empty array (A + nil is dcc64's E2008), an array joined to itself, C := C + [X] in a loop, and the
  arrays' elements still the same objects, classes and routines after the join. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TShape = class
  public
    Name: string;
    constructor Create(const AName: string);
  end;
  TShapeClass = class of TShape;
  TCircle = class(TShape);
  TSquare = class(TShape);

  TStep = procedure(var N: Integer);
  TEvent = procedure(Sender: TObject) of object;

  TListener = class
  public
    Tag: Integer;
    procedure Heard(Sender: TObject);
  end;

  TShapes = array of TShape;
  TKinds = array of TShapeClass;
  TSteps = array of TStep;
  TEvents = array of TEvent;
  TNamed = array of IInterface;

constructor TShape.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

procedure TListener.Heard(Sender: TObject);
begin
  Write(' heard', Tag);
end;

procedure Double(var N: Integer);
begin
  N := N * 2;
end;

procedure Increment(var N: Integer);
begin
  Inc(N);
end;

function Names(const A: TShapes): string;
var
  Shape: TShape;
begin
  Result := IntToStr(Length(A)) + ':';
  for Shape in A do
    Result := Result + ' ' + Shape.Name;
end;

var
  A, B, C: TShapes;
  Kinds: TKinds;
  Steps: TSteps;
  Events: TEvents;
  Counted: TNamed;
  First, Second: TListener;
  Kind: TShapeClass;
  Step: TStep;
  Event: TEvent;
  N, I: Integer;
begin
  A := [TShape.Create('a1'), TShape.Create('a2')];
  B := [TCircle.Create('b1')];
  C := A + B;
  WriteLn(Names(C), ' ', C[0] = A[0], ' ', C[2] = B[0]);
  C := B + [TSquare.Create('s1')] + A;
  WriteLn(Names(C));
  C := [C[3]] + C;
  WriteLn(Names(C));
  C[2].Free;
  C := nil;
  C := C + A;
  WriteLn(Names(C), ' ', Names(A + A));
  C := nil;
  for I := 0 to High(A) do
    C := C + [A[I]];
  WriteLn(Names(C));

  Kinds := [TShape, TCircle];
  Kinds := Kinds + [TSquare];
  Kinds := [TSquare] + Kinds;
  Write(Length(Kinds));
  for Kind in Kinds do
    Write(' ', Kind.ClassName);
  WriteLn;

  Steps := [Double];
  Steps := Steps + [Increment, Double];
  N := 1;
  for Step in Steps do
    Step(N);
  WriteLn(Length(Steps), ' ', N);

  First := TListener.Create;
  First.Tag := 1;
  Second := TListener.Create;
  Second.Tag := 2;
  Events := [First.Heard];
  Events := Events + [Second.Heard] + Events;
  Write(Length(Events));
  for Event in Events do
    Event(nil);
  WriteLn;

  Counted := [TInterfacedObject.Create];
  Counted := Counted + Counted + [nil];
  WriteLn(Length(Counted), ' ', Counted[0] = Counted[1], ' ', Counted[2] = nil);
  Counted := nil;

  for I := 0 to High(A) do
    A[I].Free;
  B[0].Free;
  C := nil;
  First.Free;
  Second.Free;
end.

(* Output:
3: a1 a2 b1 TRUE TRUE
4: b1 s1 a1 a2
5: a2 b1 s1 a1 a2
2: a1 a2 4: a1 a2 a1 a2
2: a1 a2
4 TSquare TShape TCircle TSquare
3 6
3 heard1 heard2 heard1
3 TRUE TRUE
*)
