interface BrandLogoProps {
  size?: number;
}

export function BrandLogo({ size = 34 }: BrandLogoProps) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 36 36"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      aria-hidden="true"
      style={{ flexShrink: 0 }}
    >
      <rect width="36" height="36" rx="9" fill="#2563EB" />
      <rect x="15" y="8" width="6" height="20" rx="1.5" fill="#FFFFFF" />
      <rect x="8" y="15" width="20" height="6" rx="1.5" fill="#FFFFFF" />
      <circle cx="28.5" cy="7.5" r="3.5" fill="#F2C94C" />
    </svg>
  );
}
