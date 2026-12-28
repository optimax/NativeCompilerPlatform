program DispidFieldReadOn;

{$APPTYPE CONSOLE}

// A method's dispid outside a class's automated section, which dcc64 37.0 reads as a field's name (E2185, E2169), read
// on as dcc64 reads it (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as
// dcc64", its probes): a directive after it another field's name, "',' or ':' expected" at its semicolon or its
// argument, a method after it their procedural type (E2070 at its name, a function's E2023), not declared, so that it
// hides no virtual method (no W1010) and its implementation is E2003; "Type expected" at the type's end or a property;
// a method on the next line read as one; a W1010 before E2185, which then is where dcc64's reading is, E2169 left out by
// dcc64's rule for errors close together. dcc64's lines. Written for these checks.

type
  TBase = class
  public
    procedure V; virtual;
    procedure W; virtual;
  end;
  T1 = class(TBase)
  public
    procedure A; dispid 1; virtual;
    procedure B;
  end;
  T2 = class(TBase)
  public
    procedure A; dispid 1; virtual; stdcall;
    procedure V;
  end;
  T3 = class(TBase)
  public
    procedure A; dispid 1; overload; virtual;
    property P: Integer read X;
  end;
  T4 = class(TBase)
  public
    procedure V; dispid 1;
    procedure B;
  end;
  T5 = class(TBase)
  public
    procedure A; dispid 1; message 3;
    procedure B;
  end;
  T6 = class(TBase)
  public
    procedure A; dispid 1; virtual;
    function F: Integer;
  end;
  T7 = class(TBase)
  public
    procedure A; dispid 1;
    procedure W;
  end;
  T8 = class(TBase)
  public
    procedure A; dispid 1; virtual
  end;

procedure TBase.V; begin end;
procedure TBase.W; begin end;
procedure T1.A; begin end;
procedure T1.B; begin end;
procedure T2.A; begin end;
procedure T2.V; begin end;
procedure T3.A; begin end;
procedure T4.V; begin end;
procedure T4.B; begin end;
procedure T5.A; begin end;
procedure T5.B; begin end;
procedure T6.A; begin end;
procedure T7.A; begin end;
procedure T7.W; begin end;
procedure T8.A; begin end;

begin
end.
