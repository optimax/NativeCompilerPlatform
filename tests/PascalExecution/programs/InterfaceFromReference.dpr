program InterfaceFromReference;

// A reference to a routine that no name reads (a pointer's target, a function's result, an element, a field named
// through a value, a property) given to an IInterface or an IUnknown, assigned, passed or cast, as dcc64 37.0 takes it
// (TO-DO-PAS "Native Pascal: IInterface From a Reference-to Value"): the reference's own interface, which a variant of it
// holds too, one for each reference, which TRef(I) reads back; nil of a nil reference. It keeps the reference until the
// last interface lets go of it; a function's result is held until the routine ends, as Delphi holds it.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRec = record R: TRI; end;
  TBox = class
    FR: TRI;
    FI: IInterface;
    property R: TRI read FR write FR;
  end;
  TNote = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

constructor TNote.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNote.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function GetRI: TRI;
begin
  Result := function: Integer begin Result := 7; end;
end;

function Noted(const Name: string; N: Integer): TRI;
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  Result := function: Integer begin if Note <> nil then Result := N else Result := -1; end;
end;

procedure SetNoted(var R: TRI; const Name: string; N: Integer);
begin
  R := Noted(Name, N);
end;

procedure Take(const I: IInterface);
begin
  WriteLn('Take ', I <> nil, ' ', TRI(I)());
end;

procedure TakeU(const U: IUnknown);
begin
  WriteLn('TakeU ', U <> nil, ' ', TRI(U)());
end;

procedure Over(const I: IInterface); overload;
begin
  WriteLn('Over IInterface');
end;

procedure Over(const R: TRI); overload;
begin
  WriteLn('Over TRI');
end;

procedure Other(const V: Variant); overload;
begin
  WriteLn('Other Variant');
end;

procedure Other(N: Integer); overload;
begin
  WriteLn('Other Integer');
end;

procedure Forms;
var
  R: TRI;
  PR: PRI;
  I, I2: IInterface;
  U: IUnknown;
  Rec: TRec;
  A: array of TRI;
  Box: TBox;
  V: Variant;
begin
  R := GetRI();
  PR := @R;
  I := PR^;
  WriteLn('PR^: ', I <> nil, ' ', TRI(I)());
  I2 := PR^;
  WriteLn('again: ', I = I2);
  V := PR^;
  I2 := V;
  WriteLn('a variant''s: ', I = I2);
  U := PR^;
  WriteLn('IUnknown: ', U = I);
  I := IInterface(PR^);
  WriteLn('IInterface(PR^): ', I = I2);
  I := IUnknown(PR^);
  WriteLn('IUnknown(PR^): ', I = I2);
  Take(PR^);
  TakeU(PR^);
  Take(GetRI);
  Take(GetRI());
  Over(PR^);
  Other(PR^);
  Other(R);
  I := GetRI;
  WriteLn('GetRI: ', TRI(I)(), ' ', I = I2);
  Rec.R := R;
  I := Rec.R;
  WriteLn('a field: ', I = I2);
  SetLength(A, 1);
  A[0] := R;
  I := A[0];
  WriteLn('an element: ', I = I2);
  Box := TBox.Create;
  Box.FR := R;
  I := Box.FR;
  WriteLn('an object''s field: ', I = I2);
  I := Box.R;
  WriteLn('a property: ', I = I2);
  Box.Free;
  I := TRI(nil);
  WriteLn('TRI(nil): ', I = nil);
  R := nil;
  I := PR^;
  WriteLn('a nil reference: ', I = nil);
end;

procedure Lifetimes;
var
  R: TRI;
  PR: PRI;
  I, I2: IInterface;
begin
  SetNoted(R, 'a', 42);
  PR := @R;
  I := PR^;
  I2 := I;
  R := nil;
  WriteLn('R cleared');
  WriteLn(TRI(I)());
  I := nil;
  WriteLn('I cleared');
  I2 := nil;
  WriteLn('I2 cleared');
  I := Noted('b', 5);
  WriteLn(TRI(I)());
  I := nil;
  WriteLn('end of Lifetimes');
end;

procedure TakeValue(I: IInterface);
begin
  WriteLn('TakeValue ', TRI(I)());
end;

function Back(const I: IInterface): IInterface;
begin
  Result := I;
end;

procedure Held;
var
  I: IInterface;
  U: IUnknown;
  Box: TBox;
  A: array of IInterface;
begin
  I := Noted('c', 1);
  I := nil;
  WriteLn('c cleared');
  U := Noted('d', 1);
  U := nil;
  WriteLn('d cleared');
  Take(Noted('e', 1));
  TakeValue(Noted('f', 1));
  I := IInterface(Noted('g', 1));
  I := nil;
  WriteLn('g cleared');
  Box := TBox.Create;
  Box.FI := Noted('h', 1);
  Box.FI := nil;
  WriteLn('h cleared');
  Box.Free;
  SetLength(A, 1);
  A[0] := Noted('i', 1);
  A[0] := nil;
  WriteLn('i cleared');
  I := Back(Noted('j', 1));
  I := nil;
  WriteLn('j cleared');
  if IInterface(Noted('k', 1)) <> nil then
    WriteLn('k not nil');
  WriteLn('end of Held');
end;

begin
  Forms;
  Lifetimes;
  Held;
  WriteLn('end');
end.

(* Output:
PR^: TRUE 7
again: TRUE
a variant's: TRUE
IUnknown: TRUE
IInterface(PR^): TRUE
IUnknown(PR^): TRUE
Take TRUE 7
TakeU TRUE 7
Take TRUE 7
Take TRUE 7
Over TRI
Other Variant
Other Integer
GetRI: 7 FALSE
a field: TRUE
an element: TRUE
an object's field: TRUE
a property: TRUE
TRI(nil): TRUE
a nil reference: TRUE
R cleared
42
I cleared
a freed
I2 cleared
5
b freed
end of Lifetimes
c freed
c cleared
d freed
d cleared
Take TRUE 1
TakeValue 1
g cleared
h cleared
i cleared
j cleared
k not nil
end of Held
k freed
j freed
i freed
h freed
g freed
f freed
e freed
end
*)
