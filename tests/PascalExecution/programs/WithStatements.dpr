program WithStatements;
{ with statements (TO-DO-PAS "Native Pascal: with Statements"), as Delphi's: each object evaluated once, before the
  statement, its members named bare in it. A record variable's fields read and written and its method called; an array's
  element, its index changed in the statement; a record through a pointer, P^ and P; a function's record result; an
  object's fields, property and methods, the variable assigned another object in the statement; an object made for the
  statement and freed in it; two objects, the last one's members first, a name neither has the routine's; an interface's
  method; a class reference's constructor and class method, and a class's named by its type. }
type
  TPoint = record
    X, Y, Tag: Integer;
    procedure Move(DX, DY: Integer);
  end;
  PPoint = ^TPoint;

  TCounter = class
  private
    FCount: Integer;
    function GetDouble: Integer;
  public
    Name: string;
    Tag: Integer;
    constructor Create(const AName: string); virtual;
    destructor Destroy; override;
    procedure Add(N: Integer);
    class function Kind: string;
    property Count: Integer read FCount write FCount;
    property Double: Integer read GetDouble;
  end;
  TCounterClass = class of TCounter;

  TLoud = class(TCounter)
    constructor Create(const AName: string); override;
  end;

  ISpeaker = interface
    procedure Speak(const Text: string);
  end;

  TSpeaker = class(TInterfacedObject, ISpeaker)
    procedure Speak(const Text: string);
  end;

procedure TPoint.Move(DX, DY: Integer);
begin
  Inc(X, DX);
  Inc(Y, DY);
end;

function TCounter.GetDouble: Integer;
begin
  Result := FCount * 2;
end;

constructor TCounter.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TCounter.Destroy;
begin
  WriteLn(Name, ' freed');
  inherited;
end;

procedure TCounter.Add(N: Integer);
begin
  Inc(FCount, N);
end;

class function TCounter.Kind: string;
begin
  Result := ClassName;
end;

constructor TLoud.Create(const AName: string);
begin
  inherited Create(AName + '!');
end;

procedure TSpeaker.Speak(const Text: string);
begin
  WriteLn('says ', Text);
end;

var
  Evaluated: Integer;

function MakePoint(X, Y: Integer): TPoint;
begin
  Inc(Evaluated);
  Result.X := X;
  Result.Y := Y;
end;

function Counter(C: TCounter): TCounter;
begin
  Inc(Evaluated);
  Result := C;
end;

var
  P: TPoint;
  Points: array[0..2] of TPoint;
  Q: PPoint;
  I: Integer;
  A, B: TCounter;
  Speaker: ISpeaker;
  Ref: TCounterClass;

begin
  with P do
  begin
    X := 1;
    Y := 2;
    Move(10, 20);
  end;
  WriteLn(P.X, ' ', P.Y);

  I := 1;
  with Points[I] do
  begin
    I := 2;
    X := 5;
    Y := 6;
  end;
  WriteLn(Points[1].X, ' ', Points[1].Y, ' ', Points[2].X);

  Q := @Points[0];
  with Q^ do
    X := 7;
  with Q do
    Y := 8;
  WriteLn(Points[0].X, ' ', Points[0].Y);

  Evaluated := 0;
  with MakePoint(3, 4) do
    WriteLn(X + Y, ' ', X * Y, ' ', Evaluated);

  A := TCounter.Create('a');
  B := TCounter.Create('b');
  Evaluated := 0;
  with Counter(A) do
  begin
    Add(5);
    Count := Count + 1;
    WriteLn(Name, ' ', Count, ' ', Double, ' ', Evaluated);
    A := B;
    Add(1);
  end;
  WriteLn(A.Name, ' ', A.Count);
  A := nil;

  with TCounter.Create('made') do
  try
    Add(3);
    WriteLn(Name, ' ', Count);
  finally
    Free;
  end;

  P.Tag := 1;
  B.Tag := 2;
  with P, B do
  begin
    Add(X);
    WriteLn(Name, ' ', Count, ' ', Y, ' ', Tag, ' ', I);
  end;
  B.Free;

  Speaker := TSpeaker.Create;
  with Speaker do
    Speak('hello');

  Ref := TLoud;
  with Ref do
    with Create('loud') do
    begin
      WriteLn(Name, ' ', Kind);
      Free;
    end;
  with TCounter do
    WriteLn(Kind);
end.

(* Output:
11 22
5 6 0
7 8
7 12 1
a 6 12 1
b 0
made 3
made freed
b 11 22 2 2
b freed
says hello
loud! TLoud
loud! freed
TCounter
*)
