program ManagementOperatorDirectives;
{ A record's Initialize, Finalize and Assign operators' directives, a record's class operator's virtual, and inline on a
  method's implementation, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators'
  Directives as dcc64's"): a calling convention other than register on Initialize, Finalize or Assign (of a parameter or
  none) E2648, E2649 or E2580, an error of the method's symbol, the first on the line of its name, a later one at its
  directive; virtual, dynamic or override on a record's class operator E1030 naming it as written, the directives after
  it taken; inline on any method's implementation (a class's, a record's, a helper's, a class method's, a constructor's,
  a destructor's, a class operator's) E1030 'INLINE', the declaration's inline or not; abstract on a record's method and
  class operator, implemented, E2167, then E2136 naming a class operator after its record ('TAbstract.Add'), another
  method alone ('M'), and E2065. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TCdecl = record
    V: Integer;
    class operator Initialize(out R: TCdecl);
    cdecl
    ;
  end;

  TStdcall = record
    V: Integer;
    class operator Finalize(var R: TStdcall);
    stdcall
    ;
  end;

  TPascal = record
    V: Integer;
    class operator Assign(var L: TPascal; const [ref] R: TPascal);
    pascal
    ;
  end;

  TSafecall = record
    V: Integer;
    class operator Initialize(out R: TSafecall);
    safecall
    ;
    class operator Finalize(var R: TSafecall);
    register
    ;
  end;

  TWinapi = record
    V: Integer;
    class operator Finalize(var R: TWinapi);
    winapi
    ;
  end;

  TBare = record
    V: Integer;
    class operator Initialize;
    cdecl;
    class operator Finalize;
    pascal;
  end;

  TThenInline = record
    V: Integer;
    class operator Initialize(out R: TThenInline);
    cdecl
    ;
    inline
    ;
    procedure M;
  end;

  TInlineThen = record
    V: Integer;
    class operator Finalize(var R: TInlineThen);
    inline
    ;
    stdcall
    ;
    procedure M;
  end;

  TTwo = record
    V: Integer;
    class operator Initialize(out R: TTwo);
    stdcall; cdecl;
  end;

  TVirtual = record
    V: Integer;
    class operator Add(const A, B: TVirtual): TVirtual;
    VIRTUAL;
    class operator Subtract(const A, B: TVirtual): TVirtual;
    dynamic;
    class operator Negative(const A: TVirtual): TVirtual;
    override;
    class operator Multiply(const A, B: TVirtual): TVirtual;
    virtual; stdcall;
    class operator Initialize(out R: TVirtual);
    Virtual
    ;
  end;

  TCls = class
    procedure M;
    procedure N; inline;
    class procedure C;
    class function F: Integer; static;
    constructor Create;
    destructor Destroy; override;
  end;

  TRec = record
    V: Integer;
    procedure M;
    class operator Initialize(out R: TRec);
    class operator Finalize(var R: TRec);
  end;

  THelp = record helper for TRec
    procedure N;
  end;

  TAbstract = record
    V: Integer;
    procedure M; abstract;
    class operator Add(const A, B: TAbstract): TAbstract; abstract;
    class operator Initialize(out R: TAbstract); abstract;
  end;

class operator TCdecl.Initialize(out R: TCdecl);
begin
end;

class operator TStdcall.Finalize(var R: TStdcall);
begin
end;

class operator TPascal.Assign(var L: TPascal; const [ref] R: TPascal);
begin
end;

class operator TSafecall.Initialize(out R: TSafecall);
begin
end;

class operator TSafecall.Finalize(var R: TSafecall);
begin
end;

class operator TWinapi.Finalize(var R: TWinapi);
begin
end;

class operator TBare.Initialize;
begin
end;

class operator TBare.Finalize;
begin
end;

class operator TThenInline.Initialize(out R: TThenInline);
begin
end;

procedure TThenInline.M;
begin
end;

class operator TInlineThen.Finalize(var R: TInlineThen);
begin
end;

procedure TInlineThen.M;
begin
end;

class operator TTwo.Initialize(out R: TTwo);
begin
end;

class operator TVirtual.Add(const A, B: TVirtual): TVirtual;
begin
end;

class operator TVirtual.Subtract(const A, B: TVirtual): TVirtual;
begin
end;

class operator TVirtual.Negative(const A: TVirtual): TVirtual;
begin
end;

class operator TVirtual.Multiply(const A, B: TVirtual): TVirtual;
begin
end;

class operator TVirtual.Initialize(out R: TVirtual);
begin
end;

procedure TCls.M;
inline;
begin
end;

procedure TCls.N;
inline;
begin
end;

class procedure TCls.C;
Inline;
begin
end;

class function TCls.F: Integer;
inline;
begin
  Result := 1;
end;

constructor TCls.Create;
inline;
begin
end;

destructor TCls.Destroy;
inline;
begin
end;

procedure TRec.M;
inline;
begin
end;

class operator TRec.Initialize(out R: TRec);
inline;
begin
end;

class operator TRec.Finalize(var R: TRec);
inline;
begin
end;

procedure THelp.N;
inline;
begin
end;

procedure TAbstract.M;
begin
end;

class operator TAbstract.Add(const A, B: TAbstract): TAbstract;
begin
end;

class operator TAbstract.Initialize(out R: TAbstract);
begin
end;

begin
end.
