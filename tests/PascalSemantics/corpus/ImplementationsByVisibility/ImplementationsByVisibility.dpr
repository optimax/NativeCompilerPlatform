program ImplementationsByVisibility;

{$APPTYPE CONSOLE}

// The declaration a method's implementation finds among its type's methods of one key, those refused (E2252) included, as
// dcc64 37.0 finds it (TO-DO-PAS "Native Pascal: A Strict Private Constructor Beside a Class Function of One Name and
// Parameters"): taken as declared, each goes in front of the first where it is more visible, else after it; the E2037 and
// E2065 lines tell which one each implementation found. dcc64's lines. Written for these checks.

type
  // A strict private constructor and a public class function of one key: the constructor's implementation finds the
  // class function.
  TC = class
  strict private
    constructor Create(A: Integer); overload;
  public
    class function Create(A: Integer): TC; overload;
  end;

  T1 = class
  private
    constructor Create(A: Integer); overload;
  public
    class function Create(A: Integer): T1; overload;
  end;

  T2 = class
  public
    class function Create(A: Integer): T2; overload;
  strict private
    constructor Create(A: Integer); overload;
  end;

  T3 = class
  public
    constructor Create(A: Integer); overload;
  strict private
    class function Create(A: Integer): T3; overload;
  end;

  T4 = class
  strict protected
    constructor Create(A: Integer); overload;
  public
    class function Create(A: Integer): T4; overload;
  end;

  T5 = class
  public
    constructor Create(A: Integer); overload;
    class function Create(A: Integer): T5; overload;
  end;

  T6 = class
  strict private
    procedure M(A: Integer); overload;
  public
    function M(A: Integer): Integer; overload;
  end;

  // Procedures of one key: the E2065s name those the implementation did not find.
  V1 = class
  strict private
    procedure M(A: Integer); overload;
  private
    procedure M(A: Integer); overload;
  end;

  V2 = class
  protected
    procedure M(A: Integer); overload;
  strict protected
    procedure M(A: Integer); overload;
  end;

  V3 = class
  strict protected
    procedure M(A: Integer); overload;
  protected
    procedure M(A: Integer); overload;
  end;

{$M+}
  V4 = class
  published
    procedure M(A: Integer); overload;
  public
    procedure M(A: Integer); overload;
  end;
{$M-}

  V5 = class
  private
    procedure M(A: Integer); overload;
  public
    procedure M(A: Integer); overload;
    procedure M(A: Integer); overload;
  end;

  V6 = class
  strict protected
    procedure M(A: Integer); overload;
  protected
    procedure M(A: Integer); overload;
  strict protected
    procedure M(A: Integer); overload;
  end;

  V7 = class
  private
    procedure M(A: Integer); overload;
  protected
    procedure M(A: Integer); overload;
  public
    procedure M(A: Integer); overload;
    procedure M(A: Integer); overload;
  end;

  V8 = class
  public
    procedure M(A: Integer); overload;
  protected
    procedure M(A: Integer); overload;
    procedure M(A: Integer); overload;
  end;

constructor TC.Create(A: Integer);
begin
end;

class function TC.Create(A: Integer): TC;
begin
  Result := nil;
end;

constructor T1.Create(A: Integer); begin end;
class function T1.Create(A: Integer): T1; begin Result := nil; end;
constructor T2.Create(A: Integer); begin end;
class function T2.Create(A: Integer): T2; begin Result := nil; end;
constructor T3.Create(A: Integer); begin end;
class function T3.Create(A: Integer): T3; begin Result := nil; end;
constructor T4.Create(A: Integer); begin end;
class function T4.Create(A: Integer): T4; begin Result := nil; end;
constructor T5.Create(A: Integer); begin end;
class function T5.Create(A: Integer): T5; begin Result := nil; end;
procedure T6.M(A: Integer); begin end;
function T6.M(A: Integer): Integer; begin Result := 0; end;
procedure V1.M(A: Integer); begin end;
procedure V2.M(A: Integer); begin end;
procedure V3.M(A: Integer); begin end;
procedure V4.M(A: Integer); begin end;
procedure V5.M(A: Integer); begin end;
procedure V6.M(A: Integer); begin end;
procedure V7.M(A: Integer); begin end;
procedure V8.M(A: Integer); begin end;

begin
end.
