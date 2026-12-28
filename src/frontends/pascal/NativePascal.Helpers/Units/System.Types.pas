unit System.Types;

{ Delphi's System.Types, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth
  part): the arrays of the built-in types, TValueRelationship, and TPoint, TRect and TSize with their common members;
  what Delphi's Windows units and the VCL take from it (TO-DO-PAS "Native Pascal: System's and System.Types' Declarations
  for Delphi's Windows Units"): DWORD, PByte, Windows' names of the records, TSmallPoint, TPointF, TSizeF and TRectF, TRect's
  corners, RT_RCDATA, and the routines of rectangles; TDirection, a list's (TO-DO-PAS "System.Classes for the VCL: Its
  Types, Constants and Small Classes"); TWaitResult, TMultiWaitEvent and IAsyncResult, the asynchronous calls' (TO-DO-PAS
  "System.Classes for the VCL: Asynchronous Results and Login Credentials"). Written for Native Pascal: nothing in it is copied from Delphi's or
  Free Pascal's run-time libraries. }

interface

type
  TStringDynArray = TArray<string>;
  TIntegerDynArray = TArray<Integer>;
  TInt64DynArray = TArray<Int64>;
  TCardinalDynArray = TArray<Cardinal>;
  TByteDynArray = TArray<Byte>;
  TWordDynArray = TArray<Word>;
  TBooleanDynArray = TArray<Boolean>;
  TDoubleDynArray = TArray<Double>;
  TSingleDynArray = TArray<Single>;

  { Windows' unsigned 32-bit integer, and System's PByte, as Delphi's System.Types names them. }
  DWORD = FixedUInt;
  PByte = System.PByte;

  { A comparison's result: below, equal to, or above. }
  TValueRelationship = -1..1;

  { Where a list's search starts: at its first item or at its last (TList.RemoveItem). }
  TDirection = (FromBeginning, FromEnd);

  { A point of 16-bit integers, as Windows packs one into a message's 32 bits (SmallPoint). }
  TSmallPoint = record
    x: SmallInt;
    y: SmallInt;
    constructor Create(AX, AY: SmallInt);
    function IsZero: Boolean;
    class operator Equal(const A, B: TSmallPoint): Boolean;
    class operator NotEqual(const A, B: TSmallPoint): Boolean;
  end;
  PSmallPoint = ^TSmallPoint;

  { A point of integers; a TSmallPoint converts to one implicitly, and one to a TSmallPoint explicitly, its coordinates
    clamped to SmallInt's range, as Delphi's (70000 is 32767). }
  TPoint = record
    X: Integer;
    Y: Integer;
    constructor Create(AX, AY: Integer);
    function IsZero: Boolean;
    procedure Offset(DX, DY: Integer);
    class operator Equal(const A, B: TPoint): Boolean;
    class operator NotEqual(const A, B: TPoint): Boolean;
    class operator Add(const A, B: TPoint): TPoint;
    class operator Subtract(const A, B: TPoint): TPoint;
    class operator Implicit(Value: TSmallPoint): TPoint;
    class operator Explicit(Value: TPoint): TSmallPoint;
  end;
  PPoint = ^TPoint;
  tagPOINT = TPoint;

  { A size of integers. }
  TSize = record
    cx: Integer;
    cy: Integer;
    constructor Create(W, H: Integer);
    property Width: Integer read cx write cx;
    property Height: Integer read cy write cy;
  end;
  PSize = ^TSize;
  SIZE = TSize;
  tagSIZE = TSize;

  { A rectangle of integers, its right and bottom edges outside it, as Windows' are; its corners, TopLeft and BottomRight,
    the same integers as points, as Delphi's variant part lays them out. Empty is the rectangle of four zeros;
    IntersectsWith whether two rectangles share a point; SetLocation moves the rectangle's top left corner to a point.
    Union (+) is the first rectangle grown to the second's edges, unless the second is turned inside out (its right left
    of its left, or its bottom above its top: one of no width or height still counts); Intersect (*) the part both
    cover; either's empty result is Empty, as Delphi's (TO-DO-PAS "Native Pascal: System.Types' TRect Operators"). = and
    <> compare the four edges. }
  TRect = record
    { Delphi's five (TO-DO-PAS "System.Types: TRect.Create Overloads"): an empty rectangle at a point; a point and a width
      and a height; the edges; two corners, and a rectangle, each kept as given or normalized (NormalizeRect). }
    constructor Create(const Origin: TPoint); overload;
    constructor Create(const Origin: TPoint; AWidth, AHeight: Integer); overload;
    constructor Create(ALeft, ATop, ARight, ABottom: Integer); overload;
    constructor Create(const P1, P2: TPoint; Normalize: Boolean = False); overload;
    constructor Create(const R: TRect; Normalize: Boolean = False); overload;
    { Left and Right swapped where Right is less, Top and Bottom where Bottom is less. }
    procedure NormalizeRect;
    class function Empty: TRect; static;
    function GetWidth: Integer;
    function GetHeight: Integer;
    procedure SetWidth(Value: Integer);
    procedure SetHeight(Value: Integer);
    function IsEmpty: Boolean;
    function Contains(const P: TPoint): Boolean;
    function IntersectsWith(const R: TRect): Boolean;
    function CenterPoint: TPoint;
    procedure Offset(DX, DY: Integer);
    procedure Inflate(DX, DY: Integer);
    procedure SetLocation(X, Y: Integer); overload;
    procedure SetLocation(const P: TPoint); overload;
    class function Union(const R1, R2: TRect): TRect; static;
    class function Intersect(const R1, R2: TRect): TRect; static;
    class operator Equal(const A, B: TRect): Boolean;
    class operator NotEqual(const A, B: TRect): Boolean;
    class operator Add(const A, B: TRect): TRect;
    class operator Multiply(const A, B: TRect): TRect;
    property Width: Integer read GetWidth write SetWidth;
    property Height: Integer read GetHeight write SetHeight;
  case Integer of
    0: (Left, Top, Right, Bottom: Integer);
    1: (TopLeft, BottomRight: TPoint);
  end;
  PRect = ^TRect;

  { A point, a size and a rectangle of reals (Single), as Delphi's, with their common members; Round and Truncate are a
    point's or a rectangle's of integers. }
  TPointF = record
    X: Single;
    Y: Single;
    constructor Create(AX, AY: Single); overload;
    constructor Create(const P: TPoint); overload;
    function IsZero: Boolean;
    function Round: TPoint;
    function Truncate: TPoint;
    class operator Equal(const A, B: TPointF): Boolean;
    class operator NotEqual(const A, B: TPointF): Boolean;
    class operator Add(const A, B: TPointF): TPointF;
    class operator Subtract(const A, B: TPointF): TPointF;
  end;
  PPointF = ^TPointF;
  tagPOINTF = TPointF;

  TSizeF = record
    cx: Single;
    cy: Single;
    constructor Create(W, H: Single);
    property Width: Single read cx write cx;
    property Height: Single read cy write cy;
  end;
  PSizeF = ^TSizeF;

  TRectF = record
    constructor Create(ALeft, ATop, ARight, ABottom: Single); overload;
    constructor Create(const R: TRect); overload;
    class function Empty: TRectF; static;
    function GetWidth: Single;
    function GetHeight: Single;
    procedure SetWidth(Value: Single);
    procedure SetHeight(Value: Single);
    function IsEmpty: Boolean;
    function Contains(const P: TPointF): Boolean;
    function IntersectsWith(const R: TRectF): Boolean;
    function CenterPoint: TPointF;
    procedure Offset(DX, DY: Single);
    procedure Inflate(DX, DY: Single);
    function Round: TRect;
    function Truncate: TRect;
    { As TRect's; a TRect is a TRectF where one is expected, and TRect(R) a TRectF's edges rounded (Round). }
    class function Union(const R1, R2: TRectF): TRectF; static;
    class function Intersect(const R1, R2: TRectF): TRectF; static;
    class operator Equal(const A, B: TRectF): Boolean;
    class operator NotEqual(const A, B: TRectF): Boolean;
    class operator Add(const A, B: TRectF): TRectF;
    class operator Multiply(const A, B: TRectF): TRectF;
    class operator Implicit(const Source: TRect): TRectF;
    class operator Explicit(const Source: TRectF): TRect;
    property Width: Single read GetWidth write SetWidth;
    property Height: Single read GetHeight write SetHeight;
  case Integer of
    0: (Left, Top, Right, Bottom: Single);
    1: (TopLeft, BottomRight: TPointF);
  end;
  PRectF = ^TRectF;

  { Which side of a rectangle SplitRect keeps. }
  TSplitRectType = (srLeft, srRight, srTop, srBottom);

  { What a wait came to, as Delphi's: the object was signaled, the time ran out, the object was abandoned (a mutex whose
    thread ended holding it), the wait failed, or an I/O completion ended it. System.SyncObjs names it and its values as
    well. }
  TWaitResult = (wrSignaled, wrTimeout, wrAbandoned, wrError, wrIOCompletion);

  { An event of the process, set and reset by hand, that threads wait for, as Delphi's TMultiWaitEvent names it (TO-DO-PAS
    "System.Classes for the VCL: Asynchronous Results and Login Credentials"): TMultiWaitEvent.Create makes one, not set;
    WaitFor waits until it is set or Timeout milliseconds pass; WaitForAll until all of Events are set, WaitForAny until one
    of them is, the first of them set in their order given as its index or as itself. An empty array of events is an
    abstract method's error, as dcc64 37.0's (System's _AbstractError: EAbstractError with SysUtils, runtime error 210
    without). Written for Native Pascal: the events share one monitor (System's TMonitor), and a change of any of them
    wakes all its waiters, so that a wait for several events looks at each of them again. Delphi's waits see only a
    SetEvent during them, not an event set before; Native Pascal's event stays set until ResetEvent. }
  TMultiWaitEvent = class
  private
    FSignaled: Boolean;
    class function DoWait(const Events: array of TMultiWaitEvent; WaitAll: Boolean; Timeout: Cardinal; out Index: Integer): TWaitResult; static;
  public
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; virtual;
    procedure SetEvent;
    procedure ResetEvent;
    class function WaitForAll(const Events: array of TMultiWaitEvent; Timeout: Cardinal = INFINITE): TWaitResult; static;
    class function WaitForAny(const Events: array of TMultiWaitEvent; Timeout: Cardinal = INFINITE): TWaitResult; overload; static;
    class function WaitForAny(const Events: array of TMultiWaitEvent; out Index: Integer; Timeout: Cardinal = INFINITE): TWaitResult; overload; static;
    class function WaitForAny(const Events: array of TMultiWaitEvent; out Event: TMultiWaitEvent; Timeout: Cardinal = INFINITE): TWaitResult; overload; static;
  end;

  { An asynchronous call's state, as Delphi's IAsyncResult names it: the object its caller gave it (AsyncContext), an event
    set once it completed (AsyncWaitEvent), whether it ran on the thread that began it (CompletedSynchronously), whether it
    completed or was cancelled, and Cancel, which asks for it to be cancelled and says whether it was. System.Classes'
    TBaseAsyncResult has it. }
  IAsyncResult = interface
    function GetAsyncContext: TObject;
    function GetAsyncWaitEvent: TMultiWaitEvent;
    function GetCompletedSynchronously: Boolean;
    function GetIsCompleted: Boolean;
    function GetIsCancelled: Boolean;
    function Cancel: Boolean;
    property AsyncContext: TObject read GetAsyncContext;
    property AsyncWaitEvent: TMultiWaitEvent read GetAsyncWaitEvent;
    property CompletedSynchronously: Boolean read GetCompletedSynchronously;
    property IsCompleted: Boolean read GetIsCompleted;
    property IsCancelled: Boolean read GetIsCancelled;
  end;

const
  LessThanValue = Low(TValueRelationship);
  EqualsValue = 0;
  GreaterThanValue = High(TValueRelationship);

  { The resource type of raw data, as Windows' MAKEINTRESOURCE(10). }
  RT_RCDATA = PChar(10);

{ A point, a size and a rectangle made of their parts; a rectangle of a point and a width and a height (Bounds). }
function Point(X, Y: Integer): TPoint;
function Rect(Left, Top, Right, Bottom: Integer): TRect;
function Bounds(Left, Top, Width, Height: Integer): TRect;
function PointF(X, Y: Single): TPointF;
function RectF(Left, Top, Right, Bottom: Single): TRectF;

{ A point of 16-bit integers of two integers, cut to 16 bits, or of a message's 32 bits, x the low 16 and y the high. }
function SmallPoint(X, Y: Integer): TSmallPoint; overload;
function SmallPoint(XY: LongWord): TSmallPoint; overload;

{ Rectangles, as Delphi's: a rectangle's width and height, and its center (TRect.CenterPoint's); RectCenter moves R to
  the center of Bounds and gives it; SplitRect the part of a rectangle of Size, or of Percent of its width or height
  (truncated), at the side SplitType names; CenteredRect a rectangle of CenteredRect's size centered in SourceRect, its
  odd pixel to the right and below. }
function RectWidth(const Rect: TRect): Integer; overload;
function RectWidth(const Rect: TRectF): Single; overload;
function RectHeight(const Rect: TRect): Integer; overload;
function RectHeight(const Rect: TRectF): Single; overload;
function CenterPoint(const Rect: TRect): TPoint;
function RectCenter(var R: TRect; const Bounds: TRect): TRect;
function SplitRect(const Rect: TRect; SplitType: TSplitRectType; Size: Integer): TRect; overload;
function SplitRect(const Rect: TRect; SplitType: TSplitRectType; Percent: Double): TRect; overload;
function CenteredRect(const SourceRect: TRect; const CenteredRect: TRect): TRect;

implementation

{ The unit does without System.SysUtils, as dcc64 37.0's does, so that a program that uses it, or Winapi.Windows, alone
  ends with Delphi's runtime errors (TO-DO-PAS "Native Pascal: Winapi.Windows Without System.SysUtils, as dcc64's"). }

{ TPoint }

constructor TPoint.Create(AX, AY: Integer);
begin
  X := AX;
  Y := AY;
end;

function TPoint.IsZero: Boolean;
begin
  Result := (X = 0) and (Y = 0);
end;

procedure TPoint.Offset(DX, DY: Integer);
begin
  Inc(X, DX);
  Inc(Y, DY);
end;

class operator TPoint.Equal(const A, B: TPoint): Boolean;
begin
  Result := (A.X = B.X) and (A.Y = B.Y);
end;

class operator TPoint.NotEqual(const A, B: TPoint): Boolean;
begin
  Result := (A.X <> B.X) or (A.Y <> B.Y);
end;

class operator TPoint.Add(const A, B: TPoint): TPoint;
begin
  Result.X := A.X + B.X;
  Result.Y := A.Y + B.Y;
end;

class operator TPoint.Subtract(const A, B: TPoint): TPoint;
begin
  Result.X := A.X - B.X;
  Result.Y := A.Y - B.Y;
end;

class operator TPoint.Implicit(Value: TSmallPoint): TPoint;
begin
  Result.X := Value.x;
  Result.Y := Value.y;
end;

class operator TPoint.Explicit(Value: TPoint): TSmallPoint;

  function Clamped(V: Integer): SmallInt;
  begin
    if V > High(SmallInt) then
      Result := High(SmallInt)
    else if V < Low(SmallInt) then
      Result := Low(SmallInt)
    else
      Result := V;
  end;

begin
  Result.x := Clamped(Value.X);
  Result.y := Clamped(Value.Y);
end;

{ TSize }

constructor TSize.Create(W, H: Integer);
begin
  cx := W;
  cy := H;
end;

{ TSmallPoint }

constructor TSmallPoint.Create(AX, AY: SmallInt);
begin
  x := AX;
  y := AY;
end;

function TSmallPoint.IsZero: Boolean;
begin
  Result := (x = 0) and (y = 0);
end;

class operator TSmallPoint.Equal(const A, B: TSmallPoint): Boolean;
begin
  Result := (A.x = B.x) and (A.y = B.y);
end;

class operator TSmallPoint.NotEqual(const A, B: TSmallPoint): Boolean;
begin
  Result := (A.x <> B.x) or (A.y <> B.y);
end;

{ TRect }

constructor TRect.Create(const Origin: TPoint);
begin
  Left := Origin.X;
  Top := Origin.Y;
  Right := Origin.X;
  Bottom := Origin.Y;
end;

constructor TRect.Create(const Origin: TPoint; AWidth, AHeight: Integer);
begin
  Left := Origin.X;
  Top := Origin.Y;
  Right := Origin.X + AWidth;
  Bottom := Origin.Y + AHeight;
end;

constructor TRect.Create(ALeft, ATop, ARight, ABottom: Integer);
begin
  Left := ALeft;
  Top := ATop;
  Right := ARight;
  Bottom := ABottom;
end;

constructor TRect.Create(const P1, P2: TPoint; Normalize: Boolean);
begin
  Left := P1.X;
  Top := P1.Y;
  Right := P2.X;
  Bottom := P2.Y;
  if Normalize then NormalizeRect;
end;

constructor TRect.Create(const R: TRect; Normalize: Boolean);
begin
  Left := R.Left;
  Top := R.Top;
  Right := R.Right;
  Bottom := R.Bottom;
  if Normalize then NormalizeRect;
end;

procedure TRect.NormalizeRect;
var
  Kept: Integer;
begin
  if Right < Left then
  begin
    Kept := Left;
    Left := Right;
    Right := Kept;
  end;
  if Bottom < Top then
  begin
    Kept := Top;
    Top := Bottom;
    Bottom := Kept;
  end;
end;

class function TRect.Empty: TRect;
begin
  Result := TRect.Create(0, 0, 0, 0);
end;

function TRect.GetWidth: Integer;
begin
  Result := Right - Left;
end;

function TRect.GetHeight: Integer;
begin
  Result := Bottom - Top;
end;

procedure TRect.SetWidth(Value: Integer);
begin
  Right := Left + Value;
end;

procedure TRect.SetHeight(Value: Integer);
begin
  Bottom := Top + Value;
end;

function TRect.IsEmpty: Boolean;
begin
  Result := (Right <= Left) or (Bottom <= Top);
end;

function TRect.Contains(const P: TPoint): Boolean;
begin
  Result := (P.X >= Left) and (P.Y >= Top) and (P.X < Right) and (P.Y < Bottom);
end;

function TRect.IntersectsWith(const R: TRect): Boolean;
begin
  Result := (Left < R.Right) and (Right > R.Left) and (Top < R.Bottom) and (Bottom > R.Top);
end;

function TRect.CenterPoint: TPoint;
begin
  Result.X := (Right - Left) div 2 + Left;
  Result.Y := (Bottom - Top) div 2 + Top;
end;

procedure TRect.Offset(DX, DY: Integer);
begin
  Inc(Left, DX);
  Inc(Right, DX);
  Inc(Top, DY);
  Inc(Bottom, DY);
end;

procedure TRect.Inflate(DX, DY: Integer);
begin
  Dec(Left, DX);
  Inc(Right, DX);
  Dec(Top, DY);
  Inc(Bottom, DY);
end;

procedure TRect.SetLocation(X, Y: Integer);
begin
  Offset(X - Left, Y - Top);
end;

procedure TRect.SetLocation(const P: TPoint);
begin
  Offset(P.X - Left, P.Y - Top);
end;

{ The lesser and the greater of two edges, integers or reals. }

function LesserEdge(A, B: Integer): Integer; overload;
begin
  if B < A then
    Result := B
  else
    Result := A;
end;

function LesserEdge(A, B: Single): Single; overload;
begin
  if B < A then
    Result := B
  else
    Result := A;
end;

function GreaterEdge(A, B: Integer): Integer; overload;
begin
  if B > A then
    Result := B
  else
    Result := A;
end;

function GreaterEdge(A, B: Single): Single; overload;
begin
  if B > A then
    Result := B
  else
    Result := A;
end;

class function TRect.Union(const R1, R2: TRect): TRect;
begin
  if (R2.Left <= R2.Right) and (R2.Top <= R2.Bottom) then
    Result := TRect.Create(LesserEdge(R1.Left, R2.Left), LesserEdge(R1.Top, R2.Top), GreaterEdge(R1.Right, R2.Right),
      GreaterEdge(R1.Bottom, R2.Bottom))
  else
    Result := R1;
  if Result.IsEmpty then
    Result := TRect.Empty;
end;

class function TRect.Intersect(const R1, R2: TRect): TRect;
begin
  Result := TRect.Create(GreaterEdge(R1.Left, R2.Left), GreaterEdge(R1.Top, R2.Top), LesserEdge(R1.Right, R2.Right),
    LesserEdge(R1.Bottom, R2.Bottom));
  if Result.IsEmpty then
    Result := TRect.Empty;
end;

class operator TRect.Equal(const A, B: TRect): Boolean;
begin
  Result := (A.Left = B.Left) and (A.Top = B.Top) and (A.Right = B.Right) and (A.Bottom = B.Bottom);
end;

class operator TRect.NotEqual(const A, B: TRect): Boolean;
begin
  Result := not (A = B);
end;

class operator TRect.Add(const A, B: TRect): TRect;
begin
  Result := TRect.Union(A, B);
end;

class operator TRect.Multiply(const A, B: TRect): TRect;
begin
  Result := TRect.Intersect(A, B);
end;

{ TPointF }

constructor TPointF.Create(AX, AY: Single);
begin
  X := AX;
  Y := AY;
end;

constructor TPointF.Create(const P: TPoint);
begin
  X := P.X;
  Y := P.Y;
end;

function TPointF.IsZero: Boolean;
begin
  Result := (X = 0) and (Y = 0);
end;

function TPointF.Round: TPoint;
begin
  Result.X := System.Round(X);
  Result.Y := System.Round(Y);
end;

function TPointF.Truncate: TPoint;
begin
  Result.X := Trunc(X);
  Result.Y := Trunc(Y);
end;

class operator TPointF.Equal(const A, B: TPointF): Boolean;
begin
  Result := (A.X = B.X) and (A.Y = B.Y);
end;

class operator TPointF.NotEqual(const A, B: TPointF): Boolean;
begin
  Result := (A.X <> B.X) or (A.Y <> B.Y);
end;

class operator TPointF.Add(const A, B: TPointF): TPointF;
begin
  Result.X := A.X + B.X;
  Result.Y := A.Y + B.Y;
end;

class operator TPointF.Subtract(const A, B: TPointF): TPointF;
begin
  Result.X := A.X - B.X;
  Result.Y := A.Y - B.Y;
end;

{ TSizeF }

constructor TSizeF.Create(W, H: Single);
begin
  cx := W;
  cy := H;
end;

{ TRectF }

constructor TRectF.Create(ALeft, ATop, ARight, ABottom: Single);
begin
  Left := ALeft;
  Top := ATop;
  Right := ARight;
  Bottom := ABottom;
end;

constructor TRectF.Create(const R: TRect);
begin
  Left := R.Left;
  Top := R.Top;
  Right := R.Right;
  Bottom := R.Bottom;
end;

class function TRectF.Empty: TRectF;
begin
  Result := TRectF.Create(0, 0, 0, 0);
end;

function TRectF.GetWidth: Single;
begin
  Result := Right - Left;
end;

function TRectF.GetHeight: Single;
begin
  Result := Bottom - Top;
end;

procedure TRectF.SetWidth(Value: Single);
begin
  Right := Left + Value;
end;

procedure TRectF.SetHeight(Value: Single);
begin
  Bottom := Top + Value;
end;

function TRectF.IsEmpty: Boolean;
begin
  Result := (Right <= Left) or (Bottom <= Top);
end;

function TRectF.Contains(const P: TPointF): Boolean;
begin
  Result := (P.X >= Left) and (P.Y >= Top) and (P.X < Right) and (P.Y < Bottom);
end;

function TRectF.IntersectsWith(const R: TRectF): Boolean;
begin
  Result := (Left < R.Right) and (Right > R.Left) and (Top < R.Bottom) and (Bottom > R.Top);
end;

function TRectF.CenterPoint: TPointF;
begin
  Result.X := (Right - Left) / 2 + Left;
  Result.Y := (Bottom - Top) / 2 + Top;
end;

procedure TRectF.Offset(DX, DY: Single);
begin
  Left := Left + DX;
  Right := Right + DX;
  Top := Top + DY;
  Bottom := Bottom + DY;
end;

procedure TRectF.Inflate(DX, DY: Single);
begin
  Left := Left - DX;
  Right := Right + DX;
  Top := Top - DY;
  Bottom := Bottom + DY;
end;

function TRectF.Round: TRect;
begin
  Result := TRect.Create(System.Round(Left), System.Round(Top), System.Round(Right), System.Round(Bottom));
end;

function TRectF.Truncate: TRect;
begin
  Result := TRect.Create(Trunc(Left), Trunc(Top), Trunc(Right), Trunc(Bottom));
end;

class function TRectF.Union(const R1, R2: TRectF): TRectF;
begin
  if (R2.Left <= R2.Right) and (R2.Top <= R2.Bottom) then
    Result := TRectF.Create(LesserEdge(R1.Left, R2.Left), LesserEdge(R1.Top, R2.Top), GreaterEdge(R1.Right, R2.Right),
      GreaterEdge(R1.Bottom, R2.Bottom))
  else
    Result := R1;
  if Result.IsEmpty then
    Result := TRectF.Empty;
end;

class function TRectF.Intersect(const R1, R2: TRectF): TRectF;
begin
  Result := TRectF.Create(GreaterEdge(R1.Left, R2.Left), GreaterEdge(R1.Top, R2.Top), LesserEdge(R1.Right, R2.Right),
    LesserEdge(R1.Bottom, R2.Bottom));
  if Result.IsEmpty then
    Result := TRectF.Empty;
end;

class operator TRectF.Equal(const A, B: TRectF): Boolean;
begin
  Result := (A.TopLeft = B.TopLeft) and (A.BottomRight = B.BottomRight);
end;

class operator TRectF.NotEqual(const A, B: TRectF): Boolean;
begin
  Result := not (A = B);
end;

class operator TRectF.Add(const A, B: TRectF): TRectF;
begin
  Result := TRectF.Union(A, B);
end;

class operator TRectF.Multiply(const A, B: TRectF): TRectF;
begin
  Result := TRectF.Intersect(A, B);
end;

class operator TRectF.Implicit(const Source: TRect): TRectF;
begin
  Result := TRectF.Create(Source);
end;

class operator TRectF.Explicit(const Source: TRectF): TRect;
begin
  Result := Source.Round;
end;

function Point(X, Y: Integer): TPoint;
begin
  Result.X := X;
  Result.Y := Y;
end;

function Rect(Left, Top, Right, Bottom: Integer): TRect;
begin
  Result.Left := Left;
  Result.Top := Top;
  Result.Right := Right;
  Result.Bottom := Bottom;
end;

function Bounds(Left, Top, Width, Height: Integer): TRect;
begin
  Result.Left := Left;
  Result.Top := Top;
  Result.Right := Left + Width;
  Result.Bottom := Top + Height;
end;

function PointF(X, Y: Single): TPointF;
begin
  Result := TPointF.Create(X, Y);
end;

function RectF(Left, Top, Right, Bottom: Single): TRectF;
begin
  Result := TRectF.Create(Left, Top, Right, Bottom);
end;

function SmallPoint(X, Y: Integer): TSmallPoint;
begin
  Result.x := SmallInt(X);
  Result.y := SmallInt(Y);
end;

function SmallPoint(XY: LongWord): TSmallPoint;
begin
  Result.x := SmallInt(XY and $FFFF);
  Result.y := SmallInt(XY shr 16);
end;

function RectWidth(const Rect: TRect): Integer;
begin
  Result := Rect.Right - Rect.Left;
end;

function RectWidth(const Rect: TRectF): Single;
begin
  Result := Rect.Right - Rect.Left;
end;

function RectHeight(const Rect: TRect): Integer;
begin
  Result := Rect.Bottom - Rect.Top;
end;

function RectHeight(const Rect: TRectF): Single;
begin
  Result := Rect.Bottom - Rect.Top;
end;

function CenterPoint(const Rect: TRect): TPoint;
begin
  Result := Rect.CenterPoint;
end;

function RectCenter(var R: TRect; const Bounds: TRect): TRect;
begin
  R.SetLocation(Bounds.Left + (RectWidth(Bounds) - RectWidth(R)) div 2, Bounds.Top + (RectHeight(Bounds) - RectHeight(R)) div 2);
  Result := R;
end;

function SplitRect(const Rect: TRect; SplitType: TSplitRectType; Size: Integer): TRect;
begin
  Result := Rect;
  case SplitType of
    srLeft: Result.Right := Rect.Left + Size;
    srRight: Result.Left := Rect.Right - Size;
    srTop: Result.Bottom := Rect.Top + Size;
    srBottom: Result.Top := Rect.Bottom - Size;
  end;
end;

function SplitRect(const Rect: TRect; SplitType: TSplitRectType; Percent: Double): TRect;
begin
  case SplitType of
    srLeft, srRight: Result := SplitRect(Rect, SplitType, Integer(Trunc(Percent * RectWidth(Rect))));
  else
    Result := SplitRect(Rect, SplitType, Integer(Trunc(Percent * RectHeight(Rect))));
  end;
end;

function CenteredRect(const SourceRect: TRect; const CenteredRect: TRect): TRect;
var
  Width, Height, X, Y: Integer;
begin
  Width := RectWidth(CenteredRect);
  Height := RectHeight(CenteredRect);
  X := (SourceRect.Left + SourceRect.Right) div 2;
  Y := (SourceRect.Top + SourceRect.Bottom) div 2;
  Result := Rect(X - Width div 2, Y - Height div 2, X + (Width + 1) div 2, Y + (Height + 1) div 2);
end;

{ TMultiWaitEvent }

var
  { The monitor of all TMultiWaitEvents: an event is set and reset holding it, which wakes its waiters, and its waits look
    at their events holding it. }
  MultiWaitMonitor: TObject;

{$IFDEF POSIX}
type
  _TTypesTimeSpec = record Sec, NSec: Int64; end;
function _types_clock_gettime(ClockId: Integer; Ts: Pointer): Integer; cdecl; external 'libSystem' name 'clock_gettime';
function MultiWaitTickCount: UInt64;
var
  Ts: _TTypesTimeSpec;
begin
  Ts.Sec := 0; Ts.NSec := 0;
  _types_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.NSec div 1000000);
end;
{$ELSE}
function MultiWaitTickCount: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
{$ENDIF}

class function TMultiWaitEvent.DoWait(const Events: array of TMultiWaitEvent; WaitAll: Boolean; Timeout: Cardinal; out Index: Integer): TWaitResult;
var
  Deadline, Now: UInt64;
  I, Count: Integer;
begin
  if Length(Events) = 0 then
    _AbstractError;
  Deadline := MultiWaitTickCount + Timeout;
  TMonitor.Enter(MultiWaitMonitor);
  try
    while True do
    begin
      Index := -1;
      Count := 0;
      for I := High(Events) downto 0 do
        if Events[I].FSignaled then
        begin
          Index := I;
          Inc(Count);
        end;
      if WaitAll and (Count = Length(Events)) or not WaitAll and (Count > 0) then
        Exit(wrSignaled);
      if Timeout = INFINITE then
        TMonitor.Wait(MultiWaitMonitor, INFINITE)
      else
      begin
        Now := MultiWaitTickCount;
        if Now >= Deadline then
          Exit(wrTimeout);
        TMonitor.Wait(MultiWaitMonitor, Cardinal(Deadline - Now));
      end;
    end;
  finally
    TMonitor.Exit(MultiWaitMonitor);
  end;
end;

function TMultiWaitEvent.WaitFor(Timeout: Cardinal): TWaitResult;
var
  Index: Integer;
begin
  Result := DoWait([Self], True, Timeout, Index);
end;

procedure TMultiWaitEvent.SetEvent;
begin
  TMonitor.Enter(MultiWaitMonitor);
  FSignaled := True;
  TMonitor.PulseAll(MultiWaitMonitor);
  TMonitor.Exit(MultiWaitMonitor);
end;

procedure TMultiWaitEvent.ResetEvent;
begin
  TMonitor.Enter(MultiWaitMonitor);
  FSignaled := False;
  TMonitor.Exit(MultiWaitMonitor);
end;

class function TMultiWaitEvent.WaitForAll(const Events: array of TMultiWaitEvent; Timeout: Cardinal): TWaitResult;
var
  Index: Integer;
begin
  Result := DoWait(Events, True, Timeout, Index);
end;

class function TMultiWaitEvent.WaitForAny(const Events: array of TMultiWaitEvent; Timeout: Cardinal): TWaitResult;
var
  Index: Integer;
begin
  Result := DoWait(Events, False, Timeout, Index);
end;

class function TMultiWaitEvent.WaitForAny(const Events: array of TMultiWaitEvent; out Index: Integer; Timeout: Cardinal): TWaitResult;
begin
  Result := DoWait(Events, False, Timeout, Index);
end;

class function TMultiWaitEvent.WaitForAny(const Events: array of TMultiWaitEvent; out Event: TMultiWaitEvent; Timeout: Cardinal): TWaitResult;
var
  Index: Integer;
begin
  Result := DoWait(Events, False, Timeout, Index);
  if Result = wrSignaled then
    Event := Events[Index]
  else
    Event := nil;
end;

initialization
  MultiWaitMonitor := TObject.Create;

finalization
  MultiWaitMonitor.Free;

end.
