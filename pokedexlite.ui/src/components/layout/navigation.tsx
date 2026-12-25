import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import {
  NavigationMenu,
  NavigationMenuItem,
  NavigationMenuLink,
  NavigationMenuList,
} from '@/components/ui/navigation-menu';

type NavigationProps = {
  pages: { path: string; label: string }[];
};

/**
 * The navigation component that dynamically renders a menu with links to different pages of the application based on the provided props.
 * @param {NavigationProps} props - The properties for the navigation component, including an array of pages with their paths and labels.
 */
function Navigation({ pages }: NavigationProps) {
  const { t } = useTranslation();

  return (
    <div className="flex w-full justify-center">
      <NavigationMenu>
        <NavigationMenuList>
          {pages.map((page) => (
            <NavigationMenuItem key={page.path}>
              <NavigationMenuLink render={<Link to={page.path} />}>
                {t(page.label)}
              </NavigationMenuLink>
            </NavigationMenuItem>
          ))}
        </NavigationMenuList>
      </NavigationMenu>
    </div>
  )
}

export default Navigation;
