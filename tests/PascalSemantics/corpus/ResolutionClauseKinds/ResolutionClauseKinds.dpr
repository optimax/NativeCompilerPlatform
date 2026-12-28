program ResolutionClauseKinds;

{$APPTYPE CONSOLE}

// A method resolution clause whose word, procedure or function, is not the interface method's kind, and a generic
// class's missing implementations, as dcc64 37.0 reports them: E2211 at the clause as the class is read, naming the
// method and the interface the clause names, a generic class's too; then the clause's method checked at the end of the
// type section as any, E2003 naming it where it does not implement the method, but of one of IInterface's the method of
// its own name where that implements it (TInterfacedObject's), else E2211 naming the clause's method; a generic class's
// definition E2291 at the end of its type section.

type
  IX = interface
    procedure M;
    function N: Integer;
  end;
  TA = class(TObject, IInterface)
    procedure Q;
    procedure IInterface.QueryInterface = Q;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;
  TB = class(TInterfacedObject, IX)
    procedure M;
    procedure IX.N = M;
  end;
  TC = class(TObject, IInterface)
    function Q(const IID: TGUID; out Obj): HResult; stdcall;
    procedure IInterface.QueryInterface = Q;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;
  TD = class(TInterfacedObject, IInterface)
    procedure Q;
    procedure IInterface.QueryInterface = Q;
  end;
  TE = class(TInterfacedObject, IX)
    procedure IX._AddRef = M;
    procedure M;
    function N: Integer;
  end;
  TG<T> = class(TInterfacedObject, IX)
    procedure M;
  end;
  TG2<T> = class(TInterfacedObject, IX)
  end;
  TG3<T> = class(TInterfacedObject, IX)
    procedure M;
    procedure IX.N = M;
  end;
  TZ = 'a'..5;

var
  J: Integer;

procedure TA.Q; begin end;
function TA._AddRef: Integer; begin Result := 0; end;
function TA._Release: Integer; begin Result := 0; end;
procedure TB.M; begin end;
function TC.Q(const IID: TGUID; out Obj): HResult; begin Result := 0; end;
function TC._AddRef: Integer; begin Result := 0; end;
function TC._Release: Integer; begin Result := 0; end;
procedure TD.Q; begin end;
procedure TE.M; begin end;
function TE.N: Integer; begin Result := 0; end;
procedure TG<T>.M; begin end;
procedure TG3<T>.M; begin end;

begin
  J := 'a';
end.
