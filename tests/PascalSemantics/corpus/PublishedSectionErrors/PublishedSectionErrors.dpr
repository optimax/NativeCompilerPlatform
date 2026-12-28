program PublishedSectionErrors;
{ A class's published section (TO-DO-PAS "Native Pascal: W1055 and E2217 for a Published Section, as dcc64"; the Language
  Reference's section 16, item 231 removed), as dcc64 37.0 reports it: W1055 at the first published word of a class where
  neither it nor an ancestor is of the $M+ state, naming it (a nested one within its outer type, a generic one by its
  type parameters' count), an empty section's too, the class then of that state for its descendants, whose first section is
  published; none for a TPersistent's descendant or a class of the $M+ state; under the warnings' switches of the token
  after the word. E2217 at the token after a published field's type that is no class or interface (a string, a record, a
  class reference, a pointer, an Integer, a dynamic array, a type parameter's whatever its constraint, a class var), one
  for two names on a line; a published property with parameters, of a pointer, a static array or a plain procedural type
  E2188, of a set of more than 4 bytes E2187, of Real48 E2186, a class property E2545, after those, a redeclared one's
  too, at the token after its type or name; a local class's after its E2059; published on the line after a field's type
  without its semicolon E1030, then a published section (the Language Reference's section 16, item 50). Written for these checks; the
  lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  System.Classes;

type
  IFoo = interface
  end;

  TRec = record
    A: Integer;
  end;

  TArr = array[0..3] of Integer;
  TDyn = array of Integer;
  TProc = procedure;
  TMeth = procedure of object;
  TRef = reference to procedure;
  TBig = set of 0..32;
  TSpan = set of 8..39;
  PInt = ^Integer;

  TPlain = class
  published
    G: Integer;
  end;

  TObj = class
  published
    F: TObject;
  end;

  TPlainChild = class(TPlain)
    H: Integer;
  end;

  TPers = class(TPersistent)
  published
    G: Integer;
    F: TObject;
  end;

{$M+}
  TMOn = class
  published
    G: Integer;
  end;

  TMDefault = class
    G: Integer;
    F: TObject;
  end;
{$M-}

  TMChild = class(TMOn)
  published
    H: string;
  end;

  TKinds = class
  published
    I: IFoo;
    S: string;
    R: TRec;
    C: TClass;
    P: Pointer;
    D: TDyn;
    G, H: Integer;
    J,
    K
    :
    Integer
    ;
    class var X: Integer;
  var
    Y: Integer;
  end;

  TEmpty = class
  published
  end;

  TTwice = class
  private
    A: TObject;
  published
    B: TObject;
  public
    C: Integer;
  published
    D: Integer;
  end;

  TNested = class
  public
    type
      TInner = class
      published
        X: Integer;
      end;
  end;

  TG<T> = class
  published
    F: T;
  end;

  TGC<T: class> = class
  published
    F: T;
  end;

{$WARN TYPEINFO_IMPLICITLY_ADDED OFF}
  TOff = class
  published
    F: TObject;
  end;
{$WARN TYPEINFO_IMPLICITLY_ADDED ON}

  TOffAfter = class
  published
  {$WARN TYPEINFO_IMPLICITLY_ADDED OFF}
    F: TObject;
  end;
{$WARN TYPEINFO_IMPLICITLY_ADDED ERROR}

  TAsError = class
  published
    F: TObject;
  end;
{$WARN TYPEINFO_IMPLICITLY_ADDED ON}

{$M+}
  TProps = class
  private
    FR: TRec;
    FP: Pointer;
    FC: PChar;
    FI: PInt;
    FA: TArr;
    FD: TDyn;
    FPr: TProc;
    FM: TMeth;
    FRf: TRef;
    FB: TBig;
    FS: TSpan;
    FV: Variant;
    FL: Int64;
    FK: TClass;
    FSS: ShortString;
    FE: Extended;
    FX: Real48;
    FY: Currency;
    class var FCls: Integer;
    class var FClsP: Pointer;
    function GetItem(I: Integer): Integer;
  published
    property R: TRec read FR;
    property P: Pointer read FP;
    property C: PChar read FC;
    property I: PInt read FI;
    property A: TArr read FA;
    property D: TDyn read FD;
    property Pr: TProc read FPr;
    property M: TMeth read FM;
    property Rf: TRef read FRf;
    property B: TBig read FB;
    property S: TSpan read FS;
    property V: Variant read FV;
    property L: Int64 read FL;
    property K: TClass read FK;
    property SS: ShortString read FSS;
    property E: Extended read FE;
    property X: Real48 read FX;
    property Y: Currency read FY;
    property Items[Index: Integer]: Integer read GetItem;
    class property Cls: Integer read FCls;
    class property ClsP: Pointer read FClsP;
    property
      Later
      :
      Pointer
      read
      FP
      ;
  end;
{$M-}

  TPropsChild = class(TProps)
  published
    property B;
    property Pr;
  end;

  TNoSemicolon = class
    F: Integer
    published
    G: Integer;
  end;

function TProps.GetItem(I: Integer): Integer;
begin
  Result := I;
end;

procedure Local;
type
  TLocal = class
  published
    L: Integer;
  end;
begin
end;

begin
  Local;
end.
