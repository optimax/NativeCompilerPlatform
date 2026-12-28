program ProceduralTypes;
{ Procedural types and method pointers (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers"): procedural
  variables of procedures and functions given a routine's name or @ and its name, called with arguments and without; a
  routine passed to a procedural parameter and returned by a function; the overload of a routine's name that has the
  type's signature; var and open array parameters through a procedural value; records and arrays of procedural values;
  nil, Assigned, @P = nil and @P <> nil (P = nil of a procedure of parameters is dcc64's E2035, as it calls P). Method pointers (of object): an event property given another object's method and
  called with the object that fires it; a bare method name in a method, bound to Self; a virtual method bound to the
  override of the object's class when the method pointer is made; a class method bound to the class it is named on. }

type
  TIntProc = procedure(X: Integer);
  TIntFunc = function(X: Integer): Integer;
  TBinary = function(A, B: Integer): Integer;
  TSwap = procedure(var A, B: Integer);
  TSum = function(const Values: array of Integer): Integer;
  TNoArguments = procedure;
  TNotifyEvent = procedure(Sender: TObject) of object;
  TNamer = function: string of object;

  TShape = class
    Name: string;
    constructor Create(const AName: string);
    function Describe: string; virtual;
    function Plain: string;
    class function Kind: string;
  end;

  TCircle = class(TShape)
    function Describe: string; override;
  end;

  TButton = class
  private
    FOnClick: TNotifyEvent;
  public
    Caption: string;
    constructor Create(const ACaption: string);
    procedure Click;
    procedure Wire;
    procedure Report(Sender: TObject);
    property OnClick: TNotifyEvent read FOnClick write FOnClick;
  end;

  TOperation = record
    Symbol: Char;
    Apply: TBinary;
  end;

constructor TShape.Create(const AName: string);
begin
  Name := AName;
end;

function TShape.Describe: string;
begin
  Result := 'shape ' + Name;
end;

function TShape.Plain: string;
begin
  Result := 'plain ' + Name;
end;

class function TShape.Kind: string;
begin
  Result := 'kind of ' + ClassName;
end;

function TCircle.Describe: string;
begin
  Result := 'circle ' + Name;
end;

constructor TButton.Create(const ACaption: string);
begin
  Caption := ACaption;
end;

procedure TButton.Click;
begin
  if Assigned(FOnClick) then FOnClick(Self) else WriteLn(Caption, ' unhandled');
end;

procedure TButton.Wire;
begin
  OnClick := Report;
end;

procedure TButton.Report(Sender: TObject);
begin
  WriteLn(Caption, ' reports ', TButton(Sender).Caption);
end;

procedure Show(X: Integer);
begin
  Write('[', X, ']');
end;

procedure Shout(X: Integer);
begin
  Write('<', X, '>');
end;

procedure Hello;
begin
  Write('(hello)');
end;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function Multiply(A, B: Integer): Integer;
begin
  Result := A * B;
end;

function Scale(X: Integer): Integer; overload;
begin
  Result := X * 10;
end;

function Scale(A, B: Integer): Integer; overload;
begin
  Result := A * B * 100;
end;

procedure Swap(var A, B: Integer);
var
  T: Integer;
begin
  T := A;
  A := B;
  B := T;
end;

function Sum(const Values: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Values) do Result := Result + Values[I];
end;

procedure Apply(P: TIntProc; X: Integer);
begin
  P(X);
end;

function Pick(Loud: Boolean): TIntProc;
begin
  if Loud then Result := Shout else Result := Show;
end;

function Compose(F: TIntFunc; X: Integer): Integer;
begin
  Result := F(F(X));
end;

var
  P: TIntProc;
  F: TIntFunc;
  B: TBinary;
  S: TSwap;
  Total: TSum;
  N: TNoArguments;
  X, Y, I: Integer;
  Operations: array[0..1] of TOperation;
  Handlers: array of TIntProc;
  Shape: TShape;
  Namer: TNamer;
  Button, Other: TButton;
begin
  P := Show;
  P(1);
  P := @Shout;
  P(2);
  Apply(Show, 3);
  Apply(@Shout, 4);
  P := Pick(True);
  P(5);
  WriteLn;
  F := Twice;
  WriteLn(F(3), ' ', Compose(Twice, 5), ' ', Compose(F, 1));
  F := Scale;
  B := Scale;
  WriteLn(F(2), ' ', B(2, 3));
  S := Swap;
  X := 1;
  Y := 2;
  S(X, Y);
  WriteLn(X, ' ', Y);
  Total := Sum;
  WriteLn(Total([1, 2, 3, 4]));
  N := Hello;
  N;
  N();
  WriteLn;
  Operations[0].Symbol := '+';
  Operations[0].Apply := Add;
  Operations[1].Symbol := '*';
  Operations[1].Apply := Multiply;
  for I := 0 to 1 do WriteLn('6 ', Operations[I].Symbol, ' 7 = ', Operations[I].Apply(6, 7));
  SetLength(Handlers, 2);
  Handlers[0] := Show;
  Handlers[1] := Shout;
  for I := 0 to High(Handlers) do Handlers[I](10 + I);
  WriteLn;
  WriteLn(Assigned(P), ' ', @P = nil, ' ', @P <> nil);
  P := nil;
  WriteLn(Assigned(P), ' ', @P = nil, ' ', @P <> nil, ' ', Assigned(F), ' ', @F <> nil);

  Shape := TCircle.Create('c');
  Namer := Shape.Describe;
  WriteLn(Namer());
  Namer := Shape.Plain;
  WriteLn(Namer());
  Namer := TCircle.Kind;
  WriteLn(Namer());
  Shape.Free;
  Button := TButton.Create('OK');
  Other := TButton.Create('Cancel');
  Button.OnClick := Other.Report;
  Button.Click;
  Other.Wire;
  Other.Click;
  Button.OnClick := nil;
  Button.Click;
  Button.Free;
  Other.Free;
end.
(* Output:
[1]<2>[3]<4><5>
6 20 4
20 600
2 1
10
(hello)(hello)
6 + 7 = 13
6 * 7 = 42
[10]<11>
TRUE FALSE TRUE
FALSE TRUE FALSE TRUE TRUE
circle c
plain c
kind of TCircle
Cancel reports OK
Cancel reports Cancel
OK unhandled
*)
