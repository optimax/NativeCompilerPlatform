program UnitsAsLibraries;
{ Units as .nlib files (TO-DO-PAS "Native Pascal: Units as .nlib"): built from the units' sources, and built against
  LibraryBase's and LibraryShapes' .nlib files without their sources, as PascalExecution's (* Libraries: *) comment asks,
  it writes the same: the units' initialization and finalization in order, their globals, routines (overloads among
  them), records with methods, enumerations, sets, typed constants, a counted interface whose class the unit keeps to
  itself, classes the program derives from and overrides, a class reference, properties, dynamic arrays and strings, and
  an exception class of the unit raised there and handled here. }

{$APPTYPE CONSOLE}

uses
  SysUtils, LibraryBase, LibraryShapes;

type
  TCircle = class(TShape)
  private
    FRadius: Double;
  protected
    function Kind: string; override;
  public
    constructor Create(const AName: string; AColor: TColor); override;
    function Area: Double; override;
  end;

constructor TCircle.Create(const AName: string; AColor: TColor);
begin
  inherited;
  FRadius := 2;
end;

function TCircle.Kind: string;
begin
  Result := 'circle';
end;

function TCircle.Area: Double;
begin
  Result := 3 * FRadius * FRadius;
end;

var
  P: TPoint;
  N: TNamed;
  Colors: TColors;
  C: TColor;
  Logger: ILogger;
  Square: TSquare;
  Shape: TShape;

begin
  WriteLn(Journal);
  P.X := 3;
  P.Y := 4;
  WriteLn(Describe(P), ' sums to ', P.Sum, ', origin ', Describe(Origin));
  N.Name := 'named';
  N.Tags := ['a', 'b'];
  WriteLn(Describe(N));
  Colors := [Red, Blue];
  for C in Colors do Write(ColorName(C), ' ');
  WriteLn(Ord(High(TColor)));

  Logger := NewLogger('log: ');
  Logger.Log('one');
  Logger.Log('two');
  WriteLn('logged ', Logger.Count);
  Logger := nil;

  Square := TSquare(Make(TSquare, 'sq', Green));
  Square.Side := 3;
  Make(TCircle, 'ci', Red);
  for Shape in Made do WriteLn(Shape.Show);
  WriteLn(Format('total %.1f, %d made', [TotalArea, Created]));
  Made[0].Name := 'renamed';
  WriteLn(Made[0].Name, ' is ', ColorName(Made[0].Color));
  for Shape in Made do
    try
      Check(Shape);
      WriteLn(Shape.Name, ' fits');
    except
      on E: EShape do WriteLn('EShape ', E.Message, ' (', E.Code, ')');
    end;
  FreeAll;
  WriteLn(Journal);
end.

(* Libraries: LibraryBase LibraryShapes *)
(* Output:
LibraryBase up; LibraryShapes up
(3, 4) sums to 7, origin (0, 0)
named #a #b
red blue 2
log: one
log: two
logged 2
green square sq of 9.0
red circle ci of 12.0
total 21.0, 2 made
renamed is green
renamed fits
EShape ci is too big (12)
LibraryBase up; LibraryShapes up; freed renamed; freed ci
log: logger freed after 2
LibraryShapes down: 2 made
LibraryBase down: LibraryBase up; LibraryShapes up; freed renamed; freed ci
*)
