export class MedicalPlanValidationError extends Error {
  constructor(errors) {
    super("Invalid medical plan");
    this.name = "MedicalPlanValidationError";
    this.errors = errors;
  }
}

export function validateMedicalPlan(plan) {
  const errors = [];

  if (!plan || typeof plan !== "object" || Array.isArray(plan)) {
    return {
      valid: false,
      errors: ["plan must be an object"],
    };
  }

  if (typeof plan.memberId !== "string" || plan.memberId.trim() === "") {
    errors.push("memberId is required");
  }

  if (typeof plan.planId !== "string" || plan.planId.trim() === "") {
    errors.push("planId is required");
  }

  if (!["active", "suspended", "terminated"].includes(plan.status)) {
    errors.push("status must be active, suspended, or terminated");
  }

  if (!["self", "spouse", "child", "dependent"].includes(plan.coverageType)) {
    errors.push("coverageType must be self, spouse, child, or dependent");
  }

  if (!Array.isArray(plan.benefits) || plan.benefits.length === 0) {
    errors.push("benefits must contain at least one benefit");
  } else {
    const invalidBenefit = plan.benefits.some(
      (benefit) =>
        !benefit ||
        typeof benefit !== "object" ||
        typeof benefit.code !== "string" ||
        benefit.code.trim() === "" ||
        typeof benefit.copay !== "number" ||
        !Number.isFinite(benefit.copay) ||
        benefit.copay < 0,
    );

    if (invalidBenefit) {
      errors.push("each benefit requires a code and a non-negative numeric copay");
    }
  }

  if (typeof plan.effectiveDate !== "string" || !isIsoDate(plan.effectiveDate)) {
    errors.push("effectiveDate must be a valid ISO date");
  }

  if (plan.expirationDate !== undefined) {
    if (typeof plan.expirationDate !== "string" ||
        !isIsoDate(plan.expirationDate)) {
      errors.push("expirationDate must be a valid ISO date");
    } else if (isIsoDate(plan.effectiveDate) &&
               plan.expirationDate < plan.effectiveDate) {
      errors.push("expirationDate cannot be before effectiveDate");
    }
  }

  return { valid: errors.length === 0, errors };
}

function isIsoDate(value) {
  if (typeof value !== "string" || !/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return false;
  }

  const [year, month, day] = value.split("-").map(Number);
  const date = new Date(Date.UTC(year, month - 1, day));
  return date.getUTCFullYear() === year &&
    date.getUTCMonth() === month - 1 &&
    date.getUTCDate() === day;
}
