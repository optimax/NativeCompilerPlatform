program RectOperators;
{ System.Types' TRect and TRectF operators (TO-DO-PAS "Native Pascal: System.Types' TRect Operators"): = and <> of
  rectangles, a rectangle with itself, equal ones apart, ones that differ in one edge; + their union and * their
  intersection, of overlapping, disjoint, touching, nested, thin, inverted and empty rectangles (a union takes the
  first rectangle and the second's edges unless the second is turned inside out, an empty result all zeros); TRect's
  and TRectF's Union and Intersect; a TRect as a TRectF (Implicit) and a TRectF as a TRect (Explicit, rounded half to
  even); RectF and PointF; TPointF's and TRectF's = of values a little apart (not equal); the VCL's form,
  OldBoundsRect <> Control.BoundsRect. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Types;

type
  TControl = class
  private
    FBounds: TRect;
  public
    property BoundsRect: TRect read FBounds write FBounds;
  end;

procedure Show(const Name: string; const R: TRect); overload;
begin
  WriteLn(Name, ': ', R.Left, ' ', R.Top, ' ', R.Right, ' ', R.Bottom);
end;

procedure Show(const Name: string; const R: TRectF); overload;
begin
  WriteLn(Name, ': ', R.Left:0:2, ' ', R.Top:0:2, ' ', R.Right:0:2, ' ', R.Bottom:0:2);
end;

var
  A, B, C, Empty, Nested: TRect;
  FA, FB, FC: TRectF;
  P, Q: TPointF;
  Control: TControl;
  Old: TRect;
begin
  A := Rect(0, 0, 10, 10);
  B := Rect(5, 5, 20, 15);
  C := Rect(30, 30, 40, 40);
  Empty := Rect(3, 3, 3, 8);
  Nested := Rect(2, 2, 4, 4);
  WriteLn(A = A, ' ', A = Rect(0, 0, 10, 10), ' ', A <> Rect(0, 0, 10, 10), ' ', A = Rect(0, 0, 10, 11), ' ',
    A <> Rect(1, 0, 10, 10), ' ', A = B);
  Show('A + B', A + B);
  Show('A * B', A * B);
  Show('A + C', A + C);
  Show('A * C', A * C);
  Show('A + Nested', A + Nested);
  Show('A * Nested', A * Nested);
  Show('A + Empty', A + Empty);
  Show('Empty + A', Empty + A);
  Show('A * Empty', A * Empty);
  Show('A + thin', A + Rect(30, 30, 30, 35));
  Show('A + inverted', A + Rect(5, 5, 2, 2));
  Show('inverted + A', Rect(5, 5, 2, 2) + A);
  Show('point + point', Rect(1, 1, 1, 1) + Rect(2, 2, 2, 2));
  Show('inverted + inverted', Rect(5, 5, 2, 2) + Rect(9, 9, 1, 1));
  Show('A * touching', A * Rect(10, 0, 20, 10));
  Show('Union', TRect.Union(B, C));
  Show('Intersect', TRect.Intersect(B, A));

  FA := RectF(0, 0, 10.5, 10);
  FB := RectF(5, 5, 20, 15.25);
  FC := A;
  Show('FC', FC);
  WriteLn(FA = FA, ' ', FA = RectF(0, 0, 10.5, 10), ' ', FA <> FB, ' ', FC = RectF(0, 0, 10, 10));
  Show('FA + FB', FA + FB);
  Show('FA * FB', FA * FB);
  Show('FA * far', FA * RectF(50, 50, 60, 60));
  Show('FA + inverted', FA + RectF(3, 3, 1, 1));
  Show('UnionF', TRectF.Union(FA, FB));
  Show('IntersectF', TRectF.Intersect(FA, FB));
  Show('TRect(FB)', TRect(FB));
  Show('TRect(2.5)', TRect(RectF(0.5, 1.5, 2.5, 3.49)));
  P := PointF(1, 2);
  Q := PointF(1.00001, 2);
  WriteLn(P = Q, ' ', P <> Q, ' ', P = PointF(1.01, 2), ' ', RectF(0, 0, 1, 1) = RectF(0, 0, 1.00001, 1));

  Control := TControl.Create;
  Control.BoundsRect := A;
  Old := Control.BoundsRect;
  WriteLn(Old <> Control.BoundsRect);
  Control.BoundsRect := B;
  WriteLn(Old <> Control.BoundsRect, ' ', Old = Control.BoundsRect);
  Control.Free;
end.

(* Output:
TRUE TRUE FALSE FALSE TRUE FALSE
A + B: 0 0 20 15
A * B: 5 5 10 10
A + C: 0 0 40 40
A * C: 0 0 0 0
A + Nested: 0 0 10 10
A * Nested: 2 2 4 4
A + Empty: 0 0 10 10
Empty + A: 0 0 10 10
A * Empty: 0 0 0 0
A + thin: 0 0 30 35
A + inverted: 0 0 10 10
inverted + A: 0 0 10 10
point + point: 1 1 2 2
inverted + inverted: 0 0 0 0
A * touching: 0 0 0 0
Union: 5 5 40 40
Intersect: 5 5 10 10
FC: 0.00 0.00 10.00 10.00
TRUE TRUE TRUE TRUE
FA + FB: 0.00 0.00 20.00 15.25
FA * FB: 5.00 5.00 10.50 10.00
FA * far: 0.00 0.00 0.00 0.00
FA + inverted: 0.00 0.00 10.50 10.00
UnionF: 0.00 0.00 20.00 15.25
IntersectF: 5.00 5.00 10.50 10.00
TRect(FB): 5 5 20 15
TRect(2.5): 0 2 2 3
FALSE TRUE FALSE FALSE
FALSE
TRUE FALSE
*)
