import type { IconName } from "../../components/icons";

// Specialty names come from the catalog, so the picture is guessed from the name.
const pictures: [RegExp, IconName][] = [
  [/cardio|heart/i, "heart-pulse"],
  [/derma|skin/i, "face-woman-shimmer-outline"],
  [/dent|tooth/i, "tooth-outline"],
  [/pedia|paedia|child/i, "baby-face-outline"],
  [/ortho|bone/i, "bone"],
  [/ophth|eye/i, "eye-outline"],
  [/neuro/i, "brain"],
  [/\bent\b|ear|nose|throat/i, "ear-hearing"],
  [/gyn|obst/i, "human-pregnant"],
  [/psych|mental/i, "head-heart-outline"],
  [/surg/i, "medical-bag"],
];

export const specialtyIcon = (name: string): IconName =>
  pictures.find(([pattern]) => pattern.test(name))?.[1] ?? "stethoscope";
