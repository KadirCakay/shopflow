import { HeartIcon, MapPinIcon, PackageIcon } from '../Icons'

/** Pages of the "Your account" area, shared by the account menu, the mobile drawer and the account sidebar. */
export const accountLinks = [
  { to: '/orders', label: 'My orders', icon: PackageIcon },
  { to: '/favorites', label: 'Favorites', icon: HeartIcon },
  { to: '/addresses', label: 'Addresses', icon: MapPinIcon },
]
