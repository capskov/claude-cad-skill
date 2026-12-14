;; keynote.lsp - keynote bubble templates, so every keynote in a set has the same shape.
;; Needs --dyn (mlhex is in dynblock.dll). Coordinates in model units; sc = viewport scale factor (48 at 1/4" = 1'-0").
;;
;; (kn-point src num cx cy tipx tipy)  single-target keynote: bubble at (cx,cy), one leader to the tip
;;                                       (put the tip on the target's outline, on the side nearest the bubble).
;; (kn-area  src num cx cy sc)         area keynote: two leaders, one leaving left and landing up-left of the bubble,
;;                                       one leaving right and landing down-right; give only the bubble centre,
;;                                       the template computes the tips (0.07" x 0.245" on paper).
;; src = handle of an existing keynote multileader of the same kind in the drawing (its style and layer are copied).
(defun kn--mk (src num cx cy tips / h)
  (setq h (apply 'mlhex (append (list src num cx cy) tips)))
  (if (fboundp 'ml-set-attr) (ml-set-attr h "NOTE" ""))
  (princ (strcat "\nKN " num " " h)) h)
(defun fboundp (s) (and (boundp s) (eval s)))
(defun kn-point (src num cx cy tx ty) (kn--mk src num cx cy (list tx ty)))
(defun kn-area (src num cx cy sc / dx dy)
  (setq dx (* 0.07 sc) dy (* 0.245 sc))
  (kn--mk src num cx cy (list (- cx dx) (+ cy dy) (+ cx dx) (- cy dy))))
(princ "\nkeynote.lsp loaded: kn-point kn-area")
