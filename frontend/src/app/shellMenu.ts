/** Open and collapsed state of the side menu, shared by the header and the sidebar. */
export interface ShellMenu {
  isCompact: boolean;
  isDrawerOpen: boolean;
  openDrawer: () => void;
  closeDrawer: () => void;
  toggleCompact: () => void;
}
