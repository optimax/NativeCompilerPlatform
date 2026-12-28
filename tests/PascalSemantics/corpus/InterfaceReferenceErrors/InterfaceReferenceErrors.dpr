program InterfaceReferenceErrors;

{ A reference to a routine that no name reads given to an IInterface or an IUnknown, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: IInterface From a Reference-to Value"): a function's result, a pointer's target, a typecast's, an
  element, a field named through a value, assigned, passed, cast, and of overloads of IInterface and a reference to type
  the reference's. To another interface, back, and named, it is E2010 or E2089; of overloads whose chosen one takes an
  IInterface the reference is read as its call, E2010 naming its result's type, E2035 for one of parameters; a function's
  procedural value named and given to another type is named by its result's type. }

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRS = reference to function(X: Integer): string;
  PRS = ^TRS;
  TRP = reference to procedure;
  PRP = ^TRP;
  TFI = function: Integer;
  IFoo = interface
    ['{5E0AE4B1-1C1D-4F7E-9C59-0D9A3D0C2E11}']
    procedure Foo;
  end;
  TRec = record R: TRI; end;
  TObj = class
    procedure M(const I: IInterface); overload;
    procedure M(const V: Variant); overload;
  end;

procedure TObj.M(const I: IInterface); begin end;
procedure TObj.M(const V: Variant); begin end;

function GetRI: TRI; begin Result := nil; end;
procedure Take(const I: IInterface); begin end;
procedure TakeU(const U: IUnknown); begin end;
procedure TakeS(const S: string); begin end;
procedure TakeO(O: TObject); begin end;
procedure A(const I: IInterface); overload; begin end;
procedure A(const V: Variant); overload; begin end;
procedure B(const I: IInterface); overload; begin end;
procedure B(N: Integer); overload; begin end;
procedure C(const V: Variant); overload; begin end;
procedure C(N: Integer); overload; begin end;
procedure E(const I: IInterface); overload; begin end;
procedure E(const R: TRI); overload; begin end;
procedure G(const I: IInterface); overload; begin end;
procedure G(P: Pointer); overload; begin end;
procedure K(const I: IInterface); overload; begin end;
procedure K(const I: IInterface; N: Integer); overload; begin end;

var
  R: TRI;
  PR: PRI;
  PS: PRS;
  RP: TRP;
  PP: PRP;
  F: TFI;
  I: IInterface;
  U: IUnknown;
  Foo: IFoo;
  Rec: TRec;
  Arr: array of TRI;
  O: TObj;
begin
  // Taken.
  I := PR^;
  I := GetRI;
  I := GetRI();
  U := PR^;
  Take(PR^);
  TakeU(PR^);
  Take(GetRI);
  I := Rec.R;
  I := Arr[0];
  I := TRI(nil);
  I := IInterface(PR^);
  U := IUnknown(PR^);
  E(PR^);
  C(PR^);
  C(R);
  // Refused.
  I := R;
  I := IInterface(R);
  Foo := PR^;
  R := I;
  Take(R);
  Take(RP);
  A(PR^);
  B(PR^);
  G(PR^);
  A(GetRI());
  A(PS^);
  A(PP^);
  O.M(PR^);
  K(PR^);
  A(TRI(nil));
  G(R);
  A(RP);
  TakeS(R);
  TakeS(F);
  TakeO(R);
end.
